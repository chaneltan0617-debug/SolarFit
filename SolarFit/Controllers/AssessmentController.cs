using System.Globalization;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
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
        private readonly ParameterService _parameters;

        public AssessmentController(
            SolarFitContext context,
            UserManager<ApplicationUser> userManager,
            AssessmentAccessService access,
            ParameterService parameters)
        {
            _context = context;
            _userManager = userManager;
            _access = access;
            _parameters = parameters;
        }

        private string CurrentUserId => _userManager.GetUserId(User)!;

        // GET /assessments?search=house
        [HttpGet("")]
        public async Task<IActionResult> Index(string? search)
        {
            var userId = CurrentUserId;
            var isInstaller = User.IsInRole(AppRoles.Installer);

            // Build the query step by step; nothing runs on the database until ToListAsync.
            var assessments = _access.ListFor(userId, isInstaller);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                assessments = assessments.Where(a => a.Name.Contains(term));
            }

            var cards = await assessments
                .OrderByDescending(a => a.UpdatedAt)
                .Select(ToCard(isInstaller))
                .ToListAsync();

            return View(new AssessmentIndexViewModel
            {
                Search = search,
                IsInstallerView = isInstaller,
                Assessments = cards
            });
        }

        // Turns an assessment into a list item inside the database query (shared with the dashboard).
        public static Expression<Func<Assessment, AssessmentCardViewModel>> ToCard(bool includeOwner)
        {
            return a => new AssessmentCardViewModel
            {
                Id = a.Id,
                Name = a.Name,
                HasGridConnection = a.HasGridConnection,
                UtilityName = a.UtilityName,
                ChosenSetup = a.ConfigurationType,
                Status = a.Status,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt,
                ApplianceCount = a.Appliances.Count,
                OwnerName = includeOwner ? a.User!.FullName : null
            };
        }

        // GET /assessments/details/5
        [HttpGet("details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var userId = CurrentUserId;
            var assessment = await _access.ViewableBy(userId, User.IsInRole(AppRoles.Installer))
                .Include(a => a.User)
                .Include(a => a.Appliances)
                .Include(a => a.BillRecords)
                .Include(a => a.Shares).ThenInclude(s => s.Installer)
                .AsSplitQuery() // one SQL query per list instead of one joined query that multiplies rows
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);
            if (assessment == null)
            {
                return NotFound();
            }

            var isOwner = assessment.UserId == userId && User.IsInRole(AppRoles.Owner);
            var model = new AssessmentDetailsViewModel
            {
                Id = assessment.Id,
                Name = assessment.Name,
                Status = assessment.Status,
                CreatedAt = assessment.CreatedAt,
                HasGridConnection = assessment.HasGridConnection,
                UtilityName = assessment.UtilityName,
                BrownoutFrequency = assessment.BrownoutFrequency,
                BackupHours = assessment.BackupHours,
                ChosenSetup = assessment.ConfigurationType,
                OwnerName = assessment.User?.FullName ?? string.Empty,
                IsOwner = isOwner,
                Appliances = assessment.Appliances
                    .OrderBy(e => e.Id)
                    .Select(e => ApplianceController.ToRow(e, isOwner))
                    .ToList(),
                HasResults = await _context.SizingResults.AnyAsync(r => r.AssessmentId == id),
                Bills = assessment.BillRecords
                    .OrderBy(b => b.MonthYear)
                    .Select(b => new BillRowViewModel
                    {
                        Id = b.Id,
                        Month = b.MonthYear,
                        KwhConsumed = b.KwhConsumed,
                        AmountPaid = b.AmountPaid
                    })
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
            await FillOptionsAsync(model);
            return View(model);
        }

        // POST /assessments/create
        [HttpPost("create")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AssessmentFormViewModel model)
        {
            await ValidateUtilityAsync(model);
            if (!ModelState.IsValid)
            {
                await FillOptionsAsync(model);
                return View(model);
            }

            // Values generated by the application, not entered by the user.
            var assessment = new Assessment
            {
                UserId = CurrentUserId,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Status = AssessmentStatus.Draft
            };
            await ApplyFormAsync(assessment, model);

            _context.Assessments.Add(assessment);
            await _context.SaveChangesAsync();

            TempData["AssessmentMessage"] = "Saved. Now list the appliances you use at this place.";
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
                NoGridConnection = !assessment.HasGridConnection,
                UtilityName = assessment.UtilityName,
                BrownoutFrequency = assessment.BrownoutFrequency
            };
            await FillOptionsAsync(model);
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

            await ValidateUtilityAsync(model);
            if (!ModelState.IsValid)
            {
                await FillOptionsAsync(model);
                return View(model);
            }

            var before = (assessment.HasGridConnection, assessment.UtilityName, assessment.BackupHours);
            await ApplyFormAsync(assessment, model);
            var after = (assessment.HasGridConnection, assessment.UtilityName, assessment.BackupHours);

            // Renaming alone doesn't affect the numbers; anything else does.
            if (before != after)
            {
                _access.RecordInputChange(assessment);
            }
            else
            {
                assessment.UpdatedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["AssessmentMessage"] = "Changes saved.";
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
                    HasGridConnection = a.HasGridConnection,
                    UtilityName = a.UtilityName,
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
                return RedirectToAction(nameof(Details), null, new { id }, "sharing");
            }

            var installer = await _userManager.FindByEmailAsync(model.InstallerEmail.Trim());
            if (installer == null || !await _userManager.IsInRoleAsync(installer, AppRoles.Installer))
            {
                TempData["AssessmentError"] = "No installer account uses that email. Ask the installer for the email they registered with.";
                return RedirectToAction(nameof(Details), null, new { id }, "sharing");
            }

            var alreadyShared = await _context.AssessmentShares
                .AnyAsync(s => s.AssessmentId == id && s.InstallerId == installer.Id);
            if (alreadyShared)
            {
                TempData["AssessmentMessage"] = $"Already shared with {installer.FullName}.";
                return RedirectToAction(nameof(Details), null, new { id }, "sharing");
            }

            _context.AssessmentShares.Add(new AssessmentShare
            {
                AssessmentId = id,
                InstallerId = installer.Id,
                SharedAt = DateTime.Now
            });
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateKey(ex))
            {
                TempData["AssessmentMessage"] = $"Already shared with {installer.FullName}.";
                return RedirectToAction(nameof(Details), null, new { id }, "sharing");
            }

            TempData["AssessmentMessage"] = $"Shared with {installer.FullName}.";
            return RedirectToAction(nameof(Details), null, new { id }, "sharing");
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

            return RedirectToAction(nameof(Details), null, new { id }, "sharing");
        }

        // POST /assessments/bills/5 - add an electricity bill (optional; used for a warning only).
        [HttpPost("bills/{id:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBill([FromRoute] int id, [Bind(Prefix = "BillForm")] BillFormViewModel model)
        {
            var assessment = await _access.FindOwnedAsync(id, CurrentUserId);
            if (assessment == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["AssessmentError"] = string.Join(" ",
                    ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct());
                return RedirectToAction(nameof(Details), null, new { id }, "bills");
            }

            if (!DateTime.TryParseExact(model.Month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
            {
                TempData["AssessmentError"] = "Choose a valid billing month.";
                return RedirectToAction(nameof(Details), null, new { id }, "bills");
            }
            if (month > DateTime.Today)
            {
                TempData["AssessmentError"] = "The billing month can't be in the future.";
                return RedirectToAction(nameof(Details), null, new { id }, "bills");
            }

            if (await _context.BillRecords.AnyAsync(b => b.AssessmentId == id && b.MonthYear == month))
            {
                TempData["AssessmentError"] = $"A bill for {month:MMMM yyyy} is already entered. Remove it first to change it.";
                return RedirectToAction(nameof(Details), null, new { id }, "bills");
            }

            _context.BillRecords.Add(new BillRecord
            {
                AssessmentId = id,
                MonthYear = month,
                KwhConsumed = model.KwhConsumed!.Value,
                AmountPaid = model.AmountPaid!.Value
            });
            assessment.UpdatedAt = DateTime.Now;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateKey(ex))
            {
                TempData["AssessmentError"] = $"A bill for {month:MMMM yyyy} is already entered. Remove it first to change it.";
                return RedirectToAction(nameof(Details), null, new { id }, "bills");
            }

            TempData["AssessmentMessage"] = $"Bill for {month:MMMM yyyy} added.";
            return RedirectToAction(nameof(Details), null, new { id }, "bills");
        }

        // POST /assessments/bills/5/remove/3
        [HttpPost("bills/{id:int}/remove/{billId:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveBill([FromRoute] int id, [FromRoute] int billId)
        {
            var assessment = await _access.FindOwnedAsync(id, CurrentUserId);
            if (assessment == null)
            {
                return NotFound();
            }

            var bill = await _context.BillRecords.FirstOrDefaultAsync(b => b.Id == billId && b.AssessmentId == id);
            if (bill != null)
            {
                _context.BillRecords.Remove(bill);
                assessment.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();
                TempData["AssessmentMessage"] = "Bill removed.";
            }

            return RedirectToAction(nameof(Details), null, new { id }, "bills");
        }

        // Copies the owner's answers onto the entity.
        private async Task ApplyFormAsync(Assessment assessment, AssessmentFormViewModel model)
        {
            var hadGrid = assessment.HasGridConnection;

            assessment.Name = model.Name.Trim();
            assessment.HasGridConnection = !model.NoGridConnection;
            assessment.UtilityName = assessment.HasGridConnection ? model.UtilityName : null;
            assessment.BrownoutFrequency = assessment.HasGridConnection ? model.BrownoutFrequency : null;

            // The answer is turned into hours using the administrator's parameters.
            assessment.BackupHours = await _parameters.GetBackupHoursAsync(assessment.BrownoutFrequency);

            // Without a grid connection only off-grid applies. Otherwise the owner chooses a setup
            // after seeing the comparison, so a change of connection clears an earlier choice.
            if (!assessment.HasGridConnection)
            {
                assessment.ConfigurationType = ConfigurationType.OffGrid;
            }
            else if (!hadGrid)
            {
                assessment.ConfigurationType = null;
            }
        }

        private static bool IsDuplicateKey(DbUpdateException exception)
            => exception.InnerException is SqlException { Number: 2601 or 2627 };

        // The posted provider must be one we offered; a form can't be trusted to contain only
        // the dropdown's choices.
        private async Task ValidateUtilityAsync(AssessmentFormViewModel model)
        {
            if (!model.NoGridConnection && !string.IsNullOrEmpty(model.UtilityName) &&
                !await _context.ElectricityRates.AnyAsync(r => r.UtilityName == model.UtilityName))
            {
                ModelState.AddModelError(nameof(model.UtilityName), "Choose a provider from the list.");
            }
        }

        private async Task FillOptionsAsync(AssessmentFormViewModel model)
        {
            model.UtilityOptions = await _context.ElectricityRates
                .Select(r => r.UtilityName)
                .Distinct()
                .OrderBy(n => n)
                .Select(n => new SelectListItem(n, n))
                .ToListAsync();
        }
    }
}
