using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;
using SolarFit.ViewModels;

namespace SolarFit.Controllers
{
    // Administrator-only area. The class-level [Authorize] applies to every action, so a
    // non-administrator who types an /admin URL directly is refused by the server.
    [Authorize(Roles = AppRoles.Administrator)]
    [Route("admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SolarFitContext _context;
        private readonly ILogger<AdminController> _logger;

        public AdminController(UserManager<ApplicationUser> userManager, SolarFitContext context, ILogger<AdminController> logger)
        {
            _userManager = userManager;
            _context = context;
            _logger = logger;
        }

        [HttpGet("")]
        public IActionResult Index()
        {
            return RedirectToAction(nameof(Users));
        }

        [HttpGet("users")]
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.OrderBy(u => u.Email).ToListAsync();

            var rows = new List<AdminUserViewModel>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                rows.Add(new AdminUserViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.FullName,
                    Location = user.Location,
                    EmailConfirmed = user.EmailConfirmed,
                    Role = roles.FirstOrDefault() ?? "(none)"
                });
            }

            return View(rows);
        }

        // Switches an account between Owner and Installer. Each user holds exactly one of the two.
        [HttpPost("users/{id}/role")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetRole([FromRoute] string id, string role)
        {
            if (role != AppRoles.Owner && role != AppRoles.Installer)
            {
                return BadRequest();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (await _userManager.IsInRoleAsync(user, AppRoles.Administrator))
            {
                TempData["AdminStatus"] = "Administrator accounts cannot be changed here.";
                return RedirectToAction(nameof(Users));
            }

            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                var current = await _userManager.GetRolesAsync(user);
                var previous = current.Where(r => r != role && (r == AppRoles.Owner || r == AppRoles.Installer)).ToArray();
                var result = previous.Length == 0
                    ? IdentityResult.Success
                    : await _userManager.RemoveFromRolesAsync(user, previous);
                if (result.Succeeded && !current.Contains(role))
                {
                    result = await _userManager.AddToRoleAsync(user, role);
                }
                if (result.Succeeded)
                {
                    result = await _userManager.UpdateSecurityStampAsync(user);
                }
                if (result.Succeeded)
                {
                    await transaction.CommitAsync();
                    TempData["AdminStatus"] = $"{user.Email} is now an {role}.";
                    return RedirectToAction(nameof(Users));
                }

                _logger.LogWarning("Role update failed for user {UserId}: {Errors}", id, string.Join(", ", result.Errors.Select(e => e.Code)));
            }
            catch (Exception ex) when (ex is DbException or DbUpdateException)
            {
                _logger.LogError(ex, "Could not update roles for user {UserId}.", id);
            }

            TempData["AdminError"] = "SolarFit couldn't change the role. Reload the users list and try again.";
            return RedirectToAction(nameof(Users));
        }

        [HttpGet("components")]
        public async Task<IActionResult> Components()
        {
            return View(await _context.Components.AsNoTracking()
                .OrderBy(c => c.Type).ThenBy(c => c.Brand).ThenBy(c => c.Model).ToListAsync());
        }

        [HttpGet("components/{id:int}")]
        public async Task<IActionResult> EditComponent(int id)
        {
            var item = await _context.Components.AsNoTracking().Include(c => c.PriceHistory)
                .SingleOrDefaultAsync(c => c.Id == id);
            if (item == null) return NotFound();

            ViewData["Item"] = item;
            return View(new ComponentPriceInput { UnitPrice = item.UnitPrice, IsActive = item.IsActive });
        }

        [HttpPost("components/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditComponent([FromRoute] int id, ComponentPriceInput input)
        {
            var item = await _context.Components.Include(c => c.PriceHistory).SingleOrDefaultAsync(c => c.Id == id);
            if (item == null) return NotFound();

            if (input.UnitPrice is decimal price && decimal.Round(price, 2) != price)
                ModelState.AddModelError(nameof(input.UnitPrice), "Enter a price with up to two decimal places.");

            var supplier = input.SupplierName?.Trim();
            var reference = input.SourceReference?.Trim();
            var priceChanged = input.UnitPrice.HasValue && item.UnitPrice != input.UnitPrice.Value;
            var recordsQuote = priceChanged || !string.IsNullOrEmpty(supplier) || input.QuoteDate.HasValue || !string.IsNullOrEmpty(reference);
            if (recordsQuote)
            {
                if (string.IsNullOrEmpty(supplier)) ModelState.AddModelError(nameof(input.SupplierName), "Enter the supplier name.");
                if (input.QuoteDate is null || input.QuoteDate.Value.Date > DateTime.Today)
                    ModelState.AddModelError(nameof(input.QuoteDate), "Enter the date on the quote or the date you checked the listing.");
                if (string.IsNullOrEmpty(reference)) ModelState.AddModelError(nameof(input.SourceReference), "Enter a quote reference or listing URL.");
            }

            if (!ModelState.IsValid)
            {
                ViewData["Item"] = item;
                return View(input);
            }

            if (recordsQuote || item.IsActive != input.IsActive)
            {
                var quoteNote = recordsQuote ? $" Quote recorded for {input.QuoteDate:yyyy-MM-dd}." : string.Empty;
                RecordChange(nameof(Component), id, $"Price: {item.UnitPrice} → {input.UnitPrice}. Available: {item.IsActive} → {input.IsActive}.{quoteNote}");
                if (recordsQuote)
                {
                    item.UnitPrice = input.UnitPrice!.Value;
                    var record = new PriceHistory
                    {
                        ComponentId = item.Id,
                        UnitPrice = item.UnitPrice,
                        EffectiveDate = DateTime.Today,
                        SupplierName = supplier,
                        QuoteDate = input.QuoteDate!.Value.Date,
                        SourceReference = reference
                    };
                    _context.PriceHistory.Add(record);
                }
                item.IsActive = input.IsActive;
                if (!await TrySaveReferenceAsync())
                {
                    ViewData["Item"] = item;
                    return View(input);
                }
                TempData["AdminStatus"] = "Component updated.";
            }
            return RedirectToAction(nameof(Components));
        }

        [HttpGet("rates")]
        public async Task<IActionResult> Rates()
        {
            return View(await _context.ElectricityRates.AsNoTracking()
                .OrderBy(r => r.UtilityName).ThenByDescending(r => r.EffectiveDate).ThenByDescending(r => r.Id)
                .ToListAsync());
        }

        [HttpGet("rates/{id:int}")]
        public async Task<IActionResult> UpdateRate(int id)
        {
            var rate = await _context.ElectricityRates.FindAsync(id);
            if (rate == null) return NotFound();

            ViewData["Rate"] = rate;
            return View(new ElectricityRateInput
            {
                RetailRate = rate.RetailRatePerKwh,
                ExportCredit = rate.ExportCreditPerKwh,
                EffectiveDate = DateTime.Today
            });
        }

        [HttpPost("rates/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRate([FromRoute] int id, ElectricityRateInput input)
        {
            var rate = await _context.ElectricityRates.FindAsync(id);
            if (rate == null) return NotFound();

            if (input.RetailRate is decimal retail && decimal.Round(retail, 4) != retail)
                ModelState.AddModelError(nameof(input.RetailRate), "Enter a rate with up to four decimal places.");
            if (input.ExportCredit is decimal credit && decimal.Round(credit, 4) != credit)
                ModelState.AddModelError(nameof(input.ExportCredit), "Enter a rate with up to four decimal places.");
            if (!ModelState.IsValid)
            {
                ViewData["Rate"] = rate;
                return View(input);
            }

            var date = input.EffectiveDate!.Value.Date;
            var existing = await _context.ElectricityRates
                .Where(r => r.UtilityName == rate.UtilityName && r.EffectiveDate == date)
                .OrderByDescending(r => r.Id).FirstOrDefaultAsync();
            if (existing == null || existing.RetailRatePerKwh != input.RetailRate || existing.ExportCreditPerKwh != input.ExportCredit)
            {
                _context.ElectricityRates.Add(new ElectricityRate
                {
                    UtilityName = rate.UtilityName,
                    RetailRatePerKwh = input.RetailRate!.Value,
                    ExportCreditPerKwh = input.ExportCredit!.Value,
                    EffectiveDate = date
                });
                RecordChange(nameof(ElectricityRate), id,
                    $"{rate.UtilityName}, effective {date:yyyy-MM-dd}. Retail: {input.RetailRate}. Export credit: {input.ExportCredit}.");
                if (!await TrySaveReferenceAsync())
                {
                    ViewData["Rate"] = rate;
                    return View(input);
                }
                TempData["AdminStatus"] = "Electricity rate saved.";
            }
            return RedirectToAction(nameof(Rates));
        }

        [HttpGet("parameters")]
        public async Task<IActionResult> Parameters()
        {
            return View(await _context.SystemParameters.AsNoTracking().OrderBy(p => p.Id).ToListAsync());
        }

        [HttpGet("parameters/{id:int}")]
        public async Task<IActionResult> EditParameter(int id)
        {
            var item = await _context.SystemParameters.FindAsync(id);
            if (item == null) return NotFound();

            ViewData["Item"] = item;
            return View(new ParameterInput { Value = item.Value, Description = item.Description });
        }

        [HttpPost("parameters/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditParameter([FromRoute] int id, ParameterInput input)
        {
            var item = await _context.SystemParameters.FindAsync(id);
            if (item == null) return NotFound();

            if (input.Value is decimal value && ParameterError(item.Key, value) is string error)
                ModelState.AddModelError(nameof(input.Value), error);
            if (ModelState.IsValid && item.Key is ParameterKeys.RateEscalation or ParameterKeys.SystemLifeYears)
            {
                var assumptions = await _context.SystemParameters.AsNoTracking()
                    .Where(p => p.Key == ParameterKeys.SystemLifeYears || p.Key == ParameterKeys.RateEscalation)
                    .ToDictionaryAsync(p => p.Key, p => p.Value);
                assumptions[item.Key] = input.Value!.Value;
                if (assumptions.TryGetValue(ParameterKeys.SystemLifeYears, out var years) &&
                    assumptions.TryGetValue(ParameterKeys.RateEscalation, out var growth) &&
                    Math.Pow(1 + (double)growth / 100, (double)years - 1) >= (double)decimal.MaxValue)
                {
                    ModelState.AddModelError(nameof(input.Value), "The rate increase and service life together exceed the range SolarFit can project.");
                }
            }
            if (!ModelState.IsValid)
            {
                ViewData["Item"] = item;
                return View(input);
            }

            var description = input.Description?.Trim() ?? string.Empty;
            if (item.Value != input.Value || item.Description != description)
            {
                RecordChange(nameof(SystemParameter), id, $"{item.Key}: {item.Value} → {input.Value}. New explanation: {description}");
                item.Value = input.Value!.Value;
                item.Description = description;
                if (!await TrySaveReferenceAsync())
                {
                    ViewData["Item"] = item;
                    return View(input);
                }
                TempData["AdminStatus"] = "Sizing assumption updated.";
            }
            return RedirectToAction(nameof(Parameters));
        }

        [HttpGet("appliances")]
        public async Task<IActionResult> Appliances()
        {
            return View(await _context.ApplianceReferences.AsNoTracking()
                .OrderBy(a => a.Category).ThenBy(a => a.Name).ToListAsync());
        }

        [HttpGet("appliances/{id:int}")]
        public async Task<IActionResult> EditAppliance(int id)
        {
            var item = await _context.ApplianceReferences.FindAsync(id);
            if (item == null) return NotFound();

            return View(new ApplianceReferenceInput
            {
                Name = item.Name, Category = item.Category, TypicalWatts = item.TypicalWatts, IsMotorLoad = item.IsMotorLoad
            });
        }

        [HttpPost("appliances/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAppliance([FromRoute] int id, ApplianceReferenceInput input)
        {
            var item = await _context.ApplianceReferences.FindAsync(id);
            if (item == null) return NotFound();
            if (!ModelState.IsValid) return View(input);

            var name = input.Name.Trim();
            var category = input.Category.Trim();
            if (item.Name != name || item.Category != category || item.TypicalWatts != input.TypicalWatts ||
                item.IsMotorLoad != input.IsMotorLoad)
            {
                RecordChange(nameof(ApplianceReference), id,
                    $"{item.Name} → {name}. Category: {item.Category} → {category}. Watts: {item.TypicalWatts} → {input.TypicalWatts}. Motor: {item.IsMotorLoad} → {input.IsMotorLoad}.");
                item.Name = name;
                item.Category = category;
                item.TypicalWatts = input.TypicalWatts!.Value;
                item.IsMotorLoad = input.IsMotorLoad;
                if (!await TrySaveReferenceAsync()) return View(input);
                TempData["AdminStatus"] = "Appliance reference updated.";
            }
            return RedirectToAction(nameof(Appliances));
        }

        private static string? ParameterError(string key, decimal value)
        {
            if (decimal.Round(value, 6) != value) return "Enter up to six decimal places.";

            return key switch
            {
                ParameterKeys.PerformanceRatio or ParameterKeys.DoDLeadAcid or ParameterKeys.DoDLiFePO4
                    or ParameterKeys.BatteryEfficiency or ParameterKeys.InverterEfficiency
                    or ParameterKeys.SimultaneityFactor when value is <= 0 or > 1 => "Enter a fraction greater than 0 and at most 1.",
                ParameterKeys.ContinuousDaytimeShare when value > 1 => "Enter a fraction from 0 to 1.",
                ParameterKeys.PeakSunHours when value is <= 0 or > 24 => "Enter more than 0 and at most 24 hours per day.",
                ParameterKeys.SystemLifeYears when value is < 1 or > 100 || decimal.Truncate(value) != value
                    => "Enter a whole number of years from 1 to 100.",
                ParameterKeys.SurgeFactor or ParameterKeys.InverterSafetyMargin when value < 1 => "Enter a multiplier of at least 1.",
                ParameterKeys.SystemVoltage or ParameterKeys.DaysOfAutonomy when value <= 0 => "Enter a value greater than 0.",
                ParameterKeys.AnnualDegradation when value > 100 => "Enter a percentage from 0 to 100.",
                _ => null
            };
        }

        private void RecordChange(string entity, int id, string details)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = _userManager.GetUserId(User),
                Action = "Update",
                EntityName = entity,
                EntityId = id.ToString(),
                Details = details,
                Timestamp = DateTime.UtcNow
            });
        }

        private async Task<bool> TrySaveReferenceAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Could not save admin reference data from {Action}.", ControllerContext.ActionDescriptor.ActionName);
                ModelState.AddModelError(string.Empty, "SolarFit couldn't save the change. Try again. If it keeps failing, reopen the record and review the values.");
                return false;
            }
        }
    }
}
