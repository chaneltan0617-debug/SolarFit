using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;
using SolarFit.Services;
using SolarFit.ViewModels;

namespace SolarFit.Controllers
{
    // Assessments: owners create, edit, delete, and share their own; installers view the ones
    // shared with them. The class-level [Authorize] admits both roles; actions that change data
    // add [Authorize(Roles = Owner)], and both attributes must pass.
    [Authorize(Roles = $"{AppRoles.Owner},{AppRoles.Installer}")]
    [Route("assessments")]
    public class AssessmentController : Controller
    {
        private readonly SolarFitContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AssessmentAccessService _access;

        public AssessmentController(
            SolarFitContext context,
            UserManager<ApplicationUser> userManager,
            AssessmentAccessService access)
        {
            _context = context;
            _userManager = userManager;
            _access = access;
        }

        private string CurrentUserId => _userManager.GetUserId(User)!;

        // GET /assessments?search=house
        [HttpGet("")]
        public async Task<IActionResult> Index(string? search)
        {
            var userId = CurrentUserId;
            var isInstaller = User.IsInRole(AppRoles.Installer);

            // Build the query step by step; nothing runs on the database until ToListAsync.
            var assessments = _context.Assessments.AsQueryable();
            assessments = isInstaller
                ? assessments.Where(a => a.Shares.Any(s => s.InstallerId == userId))
                : assessments.Where(a => a.UserId == userId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                assessments = assessments.Where(a => a.Name.Contains(term));
            }

            var cards = await assessments
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new AssessmentCardViewModel
                {
                    Id = a.Id,
                    Name = a.Name,
                    ConfigurationType = a.ConfigurationType,
                    Status = a.Status,
                    CreatedAt = a.CreatedAt,
                    ApplianceCount = a.Appliances.Count,
                    OwnerName = isInstaller ? a.User!.FullName : null
                })
                .ToListAsync();

            return View(new AssessmentIndexViewModel
            {
                Search = search,
                IsInstallerView = isInstaller,
                Assessments = cards
            });
        }

        // GET /assessments/details/5
        [HttpGet("details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var userId = CurrentUserId;
            if (!await _access.CanViewAsync(id, userId))
            {
                return NotFound();
            }

            var assessment = await _context.Assessments
                .Include(a => a.User)
                .Include(a => a.SelectedPanel)
                .Include(a => a.SelectedBattery)
                .Include(a => a.Appliances)
                .Include(a => a.Shares).ThenInclude(s => s.Installer)
                .AsSplitQuery() // one SQL query per list instead of one joined query that multiplies rows
                .AsNoTracking()
                .FirstAsync(a => a.Id == id);

            var isOwner = assessment.UserId == userId;
            var model = new AssessmentDetailsViewModel
            {
                Id = assessment.Id,
                Name = assessment.Name,
                ConfigurationType = assessment.ConfigurationType,
                Status = assessment.Status,
                CreatedAt = assessment.CreatedAt,
                UtilityName = assessment.UtilityName,
                PanelLabel = assessment.SelectedPanel == null ? "(none)" : ComponentLabel(assessment.SelectedPanel),
                BatteryLabel = assessment.SelectedBattery == null ? null : ComponentLabel(assessment.SelectedBattery),
                BackupHours = assessment.BackupHours,
                OwnerName = assessment.User?.FullName ?? string.Empty,
                IsOwner = isOwner,
                Appliances = assessment.Appliances
                    .OrderBy(e => e.Id)
                    .Select(e => ApplianceController.ToRow(e, isOwner))
                    .ToList()
            };

            if (isOwner)
            {
                model.References = await _context.ApplianceReferences
                    .OrderBy(r => r.Category).ThenBy(r => r.Name)
                    .Select(r => new ApplianceReferenceOption
                    {
                        Name = r.Name,
                        TypicalWatts = r.TypicalWatts,
                        Category = r.Category,
                        IsMotorLoad = r.IsMotorLoad
                    })
                    .ToListAsync();

                model.Shares = assessment.Shares
                    .OrderBy(s => s.SharedAt)
                    .Select(s => new ShareRowViewModel
                    {
                        ShareId = s.Id,
                        InstallerName = s.Installer?.FullName ?? string.Empty,
                        InstallerEmail = s.Installer?.Email ?? string.Empty,
                        SharedAt = s.SharedAt
                    })
                    .ToList();
            }

            return View(model);
        }

        // GET /assessments/create
        [HttpGet("create")]
        [Authorize(Roles = AppRoles.Owner)]
        public async Task<IActionResult> Create()
        {
            var model = new AssessmentFormViewModel();
            await FillOptionsAsync(model, null);
            return View(model);
        }

        // POST /assessments/create
        [HttpPost("create")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AssessmentFormViewModel model)
        {
            await ValidateChoicesAsync(model, null);
            if (!ModelState.IsValid)
            {
                await FillOptionsAsync(model, null);
                return View(model);
            }

            // Values generated by the application, not entered by the user.
            var assessment = new Assessment
            {
                UserId = CurrentUserId,
                CreatedAt = DateTime.Now,
                Status = AssessmentStatus.Draft
            };
            ApplyForm(assessment, model);

            _context.Assessments.Add(assessment);
            await _context.SaveChangesAsync();

            TempData["AssessmentMessage"] = "Assessment created. Now add your appliances.";
            return RedirectToAction(nameof(Details), new { id = assessment.Id });
        }

        // GET /assessments/edit/5
        [HttpGet("edit/{id:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        public async Task<IActionResult> Edit(int id)
        {
            var assessment = await _access.FindOwnedAsync(id, CurrentUserId);
            if (assessment == null)
            {
                return NotFound();
            }

            var model = new AssessmentFormViewModel
            {
                Id = assessment.Id,
                Name = assessment.Name,
                ConfigurationType = assessment.ConfigurationType,
                BackupHours = assessment.BackupHours,
                UtilityName = assessment.UtilityName,
                SelectedPanelId = assessment.SelectedPanelId,
                SelectedBatteryId = assessment.SelectedBatteryId
            };
            await FillOptionsAsync(model, assessment);
            return View(model);
        }

        // POST /assessments/edit/5
        [HttpPost("edit/{id:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, AssessmentFormViewModel model)
        {
            // [FromRoute]: id must come from the URL. Without it, a form field named "Id" would
            // take precedence (form values are read before route values) and this check would
            // compare the form's Id with itself.
            if (id != model.Id)
            {
                return NotFound();
            }

            var assessment = await _access.FindOwnedAsync(id, CurrentUserId);
            if (assessment == null)
            {
                return NotFound();
            }

            await ValidateChoicesAsync(model, assessment);
            if (!ModelState.IsValid)
            {
                await FillOptionsAsync(model, assessment);
                return View(model);
            }

            var before = (assessment.ConfigurationType, assessment.BackupHours, assessment.UtilityName,
                assessment.SelectedPanelId, assessment.SelectedBatteryId);
            ApplyForm(assessment, model);
            var after = (assessment.ConfigurationType, assessment.BackupHours, assessment.UtilityName,
                assessment.SelectedPanelId, assessment.SelectedBatteryId);

            // Renaming alone doesn't affect the numbers; anything else does.
            if (before != after)
            {
                _access.MarkOutdated(assessment);
            }

            await _context.SaveChangesAsync();

            TempData["AssessmentMessage"] = "Assessment updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET /assessments/delete/5 - confirmation page; nothing is deleted yet.
        [HttpGet("delete/{id:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = CurrentUserId;
            var model = await _context.Assessments
                .Where(a => a.Id == id && a.UserId == userId)
                .Select(a => new AssessmentDeleteViewModel
                {
                    Id = a.Id,
                    Name = a.Name,
                    ConfigurationType = a.ConfigurationType,
                    Status = a.Status,
                    CreatedAt = a.CreatedAt,
                    ApplianceCount = a.Appliances.Count,
                    ShareCount = a.Shares.Count
                })
                .FirstOrDefaultAsync();

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        // POST /assessments/delete/5 - the confirmed delete.
        [HttpPost("delete/{id:int}"), ActionName("Delete")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
        {
            var assessment = await _access.FindOwnedAsync(id, CurrentUserId);
            if (assessment != null)
            {
                // Appliances, bills, results, shares, and quotations are removed by cascade delete.
                _context.Assessments.Remove(assessment);
                await _context.SaveChangesAsync();
                TempData["AssessmentMessage"] = $"\"{assessment.Name}\" was deleted.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST /assessments/share/5 - give an installer read access.
        [HttpPost("share/{id:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Share([FromRoute] int id, [Bind(Prefix = "ShareForm")] ShareFormViewModel model)
        {
            var assessment = await _access.FindOwnedAsync(id, CurrentUserId);
            if (assessment == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["AssessmentError"] = "Enter a valid installer email address.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var installer = await _userManager.FindByEmailAsync(model.InstallerEmail.Trim());
            if (installer == null || !await _userManager.IsInRoleAsync(installer, AppRoles.Installer))
            {
                TempData["AssessmentError"] = "No installer account uses that email. Ask the installer for the email they registered with.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var alreadyShared = await _context.AssessmentShares
                .AnyAsync(s => s.AssessmentId == id && s.InstallerId == installer.Id);
            if (alreadyShared)
            {
                TempData["AssessmentMessage"] = $"Already shared with {installer.FullName}.";
                return RedirectToAction(nameof(Details), new { id });
            }

            _context.AssessmentShares.Add(new AssessmentShare
            {
                AssessmentId = id,
                InstallerId = installer.Id,
                SharedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();

            TempData["AssessmentMessage"] = $"Shared with {installer.FullName}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST /assessments/unshare/5/12 - remove an installer's access.
        [HttpPost("unshare/{id:int}/{shareId:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unshare([FromRoute] int id, [FromRoute] int shareId)
        {
            var assessment = await _access.FindOwnedAsync(id, CurrentUserId);
            if (assessment == null)
            {
                return NotFound();
            }

            var share = await _context.AssessmentShares
                .FirstOrDefaultAsync(s => s.Id == shareId && s.AssessmentId == id);
            if (share != null)
            {
                _context.AssessmentShares.Remove(share);
                await _context.SaveChangesAsync();
                TempData["AssessmentMessage"] = "The installer no longer has access.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // Copies the owner's form input onto the entity.
        private static void ApplyForm(Assessment assessment, AssessmentFormViewModel model)
        {
            assessment.Name = model.Name.Trim();
            assessment.ConfigurationType = model.ConfigurationType;
            assessment.UtilityName = model.UtilityName;
            assessment.SelectedPanelId = model.SelectedPanelId;

            // A grid-tied system has no battery, and only hybrid uses backup hours.
            assessment.SelectedBatteryId = model.ConfigurationType == ConfigurationType.GridTied
                ? null
                : model.SelectedBatteryId;
            assessment.BackupHours = model.ConfigurationType == ConfigurationType.Hybrid
                ? model.BackupHours
                : 0;
        }

        // Checks the dropdown values against the database: a posted form can't be trusted to
        // contain only the choices we offered. An item already chosen on this assessment stays
        // valid even if the administrator has since deactivated it.
        private async Task ValidateChoicesAsync(AssessmentFormViewModel model, Assessment? existing)
        {
            if (!string.IsNullOrEmpty(model.UtilityName) &&
                !await _context.ElectricityRates.AnyAsync(r => r.UtilityName == model.UtilityName))
            {
                ModelState.AddModelError(nameof(model.UtilityName), "Choose a utility from the list.");
            }

            if (model.SelectedPanelId != null &&
                !await IsChoosableAsync(model.SelectedPanelId.Value, ComponentType.Panel, existing?.SelectedPanelId))
            {
                ModelState.AddModelError(nameof(model.SelectedPanelId), "Choose a panel from the list.");
            }

            if (model.ConfigurationType != ConfigurationType.GridTied && model.SelectedBatteryId != null &&
                !await IsChoosableAsync(model.SelectedBatteryId.Value, ComponentType.Battery, existing?.SelectedBatteryId))
            {
                ModelState.AddModelError(nameof(model.SelectedBatteryId), "Choose a battery from the list.");
            }
        }

        private async Task<bool> IsChoosableAsync(int componentId, ComponentType type, int? currentId)
        {
            return await _context.Components.AnyAsync(c =>
                c.Id == componentId && c.Type == type && (c.IsActive || c.Id == currentId));
        }

        // Fills the three dropdowns: utilities, active panels, and active batteries.
        private async Task FillOptionsAsync(AssessmentFormViewModel model, Assessment? existing)
        {
            model.UtilityOptions = await _context.ElectricityRates
                .Select(r => r.UtilityName)
                .Distinct()
                .OrderBy(n => n)
                .Select(n => new SelectListItem(n, n))
                .ToListAsync();

            var currentPanelId = existing?.SelectedPanelId;
            var currentBatteryId = existing?.SelectedBatteryId;
            var components = await _context.Components
                .Where(c => c.Type != ComponentType.Inverter && (c.IsActive || c.Id == currentPanelId || c.Id == currentBatteryId))
                .OrderBy(c => c.Brand).ThenBy(c => c.Model)
                .AsNoTracking()
                .ToListAsync();

            model.PanelOptions = components
                .Where(c => c.Type == ComponentType.Panel)
                .Select(c => new SelectListItem(ComponentLabel(c), c.Id.ToString()))
                .ToList();
            model.BatteryOptions = components
                .Where(c => c.Type == ComponentType.Battery)
                .Select(c => new SelectListItem(ComponentLabel(c), c.Id.ToString()))
                .ToList();
        }

        // e.g. "Jinko Solar Tiger Neo 580 Wp (580 Wp, ₱7,500)" or "... (LiFePO4, 4,800 Wh, ₱68,000)"
        private static string ComponentLabel(Component c)
        {
            var chemistry = c.Chemistry == null ? string.Empty : c.Chemistry.Value.GetDisplayName() + ", ";
            return $"{c.Brand} {c.Model} ({chemistry}{c.RatingValue:N0} {c.RatingUnit}, {c.UnitPrice:C0})";
        }
    }
}
