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
    // Runs the sizing and shows the results. The calculations live in SizingService and
    // SizingRunService; this controller only checks access, calls them, and fills ViewModels.
    [Authorize(Roles = $"{AppRoles.Owner},{AppRoles.Installer}")]
    [Route("sizing")]
    public class SizingController : Controller
    {
        private readonly SolarFitContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AssessmentAccessService _access;
        private readonly SizingRunService _runner;
        private readonly ISizingService _sizing;
        private readonly IFinancialService _finance;

        public SizingController(
            SolarFitContext context,
            UserManager<ApplicationUser> userManager,
            AssessmentAccessService access,
            SizingRunService runner,
            ISizingService sizing,
            IFinancialService finance)
        {
            _context = context;
            _userManager = userManager;
            _access = access;
            _runner = runner;
            _sizing = sizing;
            _finance = finance;
        }

        private string CurrentUserId => _userManager.GetUserId(User)!;

        // POST /sizing/compute/5
        [HttpPost("compute/{assessmentId:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Compute([FromRoute] int assessmentId, [FromForm] bool returnToCompare = false)
        {
            if (!await _access.ListFor(CurrentUserId, isInstaller: false).AnyAsync(a => a.Id == assessmentId))
            {
                return NotFound();
            }

            var errors = await _runner.RunAsync(assessmentId, CurrentUserId);
            if (errors.Count > 0)
            {
                if (returnToCompare)
                {
                    TempData["CompareError"] = string.Join(" ", errors);
                    return RedirectToAction(nameof(Compare), new { assessmentId });
                }

                // Shown on the Details page, where the owner can fix the appliance list.
                TempData["SizingErrors"] = string.Join("\n", errors);
                return RedirectToAction("Details", "Assessment", new { id = assessmentId });
            }

            return RedirectToAction(returnToCompare ? nameof(Compare) : nameof(Result), new { assessmentId });
        }

        // GET /sizing/result/5
        [HttpGet("result/{assessmentId:int}")]
        public async Task<IActionResult> Result(int assessmentId)
        {
            var userId = CurrentUserId;
            var assessment = await _access.ViewableBy(userId, User.IsInRole(AppRoles.Installer))
                .Include(a => a.Appliances)
                .Include(a => a.BillRecords)
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == assessmentId);
            if (assessment == null)
            {
                return NotFound();
            }

            var results = await _context.SizingResults
                .Include(r => r.PanelComponent)
                .Include(r => r.BatteryComponent)
                .Include(r => r.InverterComponent)
                .Where(r => r.AssessmentId == assessmentId)
                .AsNoTracking()
                .ToListAsync();

            if (results.Count == 0)
            {
                TempData["AssessmentMessage"] = "This assessment hasn't been sized yet.";
                return RedirectToAction("Details", "Assessment", new { id = assessmentId });
            }

            // All setups share the same load profile and parameter snapshot.
            var first = results[0];
            var snapshot = SizingRunService.ReadSnapshot(first.ParametersSnapshot);
            if (snapshot == null) return UnreadableResults(assessmentId);
            decimal Assumption(string key) => snapshot.FirstOrDefault(s => s.Key == key)?.Value ?? 0;

            var model = new SizingResultPageViewModel
            {
                AssessmentId = assessment.Id,
                Name = assessment.Name,
                IsOwner = assessment.UserId == userId && User.IsInRole(AppRoles.Owner),
                IsOutdated = assessment.Status == AssessmentStatus.Outdated,
                HasUpdatedEquipmentPrices = results.Any(EquipmentPriceChanged),
                HasGridConnection = assessment.HasGridConnection,
                ComputedAt = first.ComputedAt,
                DailyEnergyWh = first.DailyEnergyWh,
                NightEnergyWh = first.NightEnergyWh,
                PeakDemandW = first.PeakDemandW,
                BillThresholdPercent = Assumption(ParameterKeys.BillDeviationThreshold),
                RateUtilityName = first.RateUtilityName,
                RetailRatePerKwh = first.RetailRatePerKwh,
                ExportCreditPerKwh = first.ExportCreditPerKwh,
                Assumptions = snapshot.Select(s => new AssumptionRowViewModel
                {
                    Key = s.Key,
                    Value = s.Value,
                    Unit = s.Unit,
                    Description = s.Description
                }).ToList(),
                // Grid-tied, hybrid, off-grid: from no battery to the largest battery.
                Setups = results
                    .OrderBy(r => SizingService.ApplicableConfigurations(true).ToList().IndexOf(r.ConfigurationType))
                    .Select(r => new SetupResultViewModel
                    {
                        Configuration = r.ConfigurationType,
                        PanelLabel = Label(r.PanelComponent),
                        PanelCount = r.PanelCount,
                        ArrayWp = r.ArrayWp,
                        InstalledArrayWp = r.InstalledArrayWp,
                        BatteryLabel = r.BatteryComponent == null ? null : Label(r.BatteryComponent),
                        BatteryChemistry = r.BatteryComponent?.Chemistry?.GetDisplayName(),
                        BatteryCount = r.BatteryCount,
                        BatteryWh = r.BatteryWh,
                        BatteryAh = r.BatteryAh,
                        InstalledBatteryWh = r.InstalledBatteryWh,
                        DepthOfDischarge = r.DepthOfDischarge,
                        EssentialLoadW = r.EssentialLoadW,
                        BackupHours = r.BackupHours,
                        InverterLabel = r.InverterComponent == null ? null : Label(r.InverterComponent),
                        InverterRatingW = r.InverterComponent?.RatingValue ?? 0,
                        InverterW = r.InverterW,
                        LargestMotorW = r.LargestMotorW,
                        Warnings = string.IsNullOrEmpty(r.Warnings) ? new List<string>() : r.Warnings.Split('\n').ToList(),
                        PeakSunHours = (double)Assumption(ParameterKeys.PeakSunHours),
                        PerformanceRatio = (double)Assumption(ParameterKeys.PerformanceRatio),
                        DaysOfAutonomy = (double)Assumption(ParameterKeys.DaysOfAutonomy),
                        SystemVoltage = (double)Assumption(ParameterKeys.SystemVoltage),
                        InverterSafetyMargin = (double)Assumption(ParameterKeys.InverterSafetyMargin),
                        SurgeFactor = (double)Assumption(ParameterKeys.SurgeFactor)
                    })
                    .ToList()
            };

            // Explain a setup that applies to the place but wasn't sized.
            if (assessment.HasGridConnection && results.All(r => r.ConfigurationType != ConfigurationType.Hybrid))
            {
                var reason = SizingService.HybridNotApplicableReason(assessment.BackupHours, assessment.Appliances);
                if (reason != null)
                {
                    model.NotSizedNotes.Add("Hybrid wasn't sized: " + reason);
                }
            }

            // Compare each entered bill with the profile (a warning only; the sizing still stands).
            model.BillChecks = assessment.BillRecords
                .OrderBy(b => b.MonthYear)
                .Select(b => _sizing.CompareWithBill(first.DailyEnergyWh, b, model.BillThresholdPercent))
                .Select(c => new BillCheckViewModel
                {
                    Month = c.Month,
                    BilledKwh = c.BilledKwh,
                    ComputedKwh = c.ComputedKwh,
                    DeviationPercent = c.DeviationPercent,
                    ExceedsThreshold = c.ExceedsThreshold
                })
                .ToList();

            if (model.IsOwner)
            {
                model.ComponentChoice = new ComponentChoiceViewModel
                {
                    SelectedPanelId = assessment.SelectedPanelId,
                    SelectedBatteryId = assessment.SelectedBatteryId
                };
                await FillComponentOptionsAsync(model.ComponentChoice);
            }

            return View(model);
        }

        // POST /sizing/components/5 - the owner's own panel/battery choice, then size again.
        [HttpPost("components/{assessmentId:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Components([FromRoute] int assessmentId, [Bind(Prefix = "ComponentChoice")] ComponentChoiceViewModel model)
        {
            if (!await _access.ListFor(CurrentUserId, isInstaller: false).AnyAsync(a => a.Id == assessmentId))
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var errors = await _runner.RunAsync(assessmentId, CurrentUserId, (model.SelectedPanelId, model.SelectedBatteryId));
            if (errors.Count > 0)
            {
                TempData["SizingErrors"] = string.Join("\n", errors);
                return RedirectToAction("Details", "Assessment", new { id = assessmentId });
            }

            TempData["SizingMessage"] = "Components updated and the system was sized again.";
            return RedirectToAction(nameof(Result), new { assessmentId });
        }

        // GET /sizing/compare/5 - the setups side by side with cost, savings, and payback.
        [HttpGet("compare/{assessmentId:int}")]
        public Task<IActionResult> Compare(int assessmentId) => RenderComparisonAsync(assessmentId, report: false);

        [HttpGet("report/{assessmentId:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public Task<IActionResult> Report(int assessmentId) => RenderComparisonAsync(assessmentId, report: true);

        private async Task<IActionResult> RenderComparisonAsync(int assessmentId, bool report)
        {
            var userId = CurrentUserId;
            var assessment = await _access.ViewableBy(userId, !report && User.IsInRole(AppRoles.Installer))
                .AsNoTracking().FirstOrDefaultAsync(a => a.Id == assessmentId);
            if (assessment == null)
            {
                return NotFound();
            }

            var results = await _context.SizingResults
                .Include(r => r.PanelComponent)
                .Include(r => r.BatteryComponent)
                .Include(r => r.InverterComponent)
                .Include(r => r.Projections)
                .Where(r => r.AssessmentId == assessmentId)
                .AsSplitQuery()
                .AsNoTracking()
                .ToListAsync();

            if (results.Count == 0)
            {
                TempData["AssessmentMessage"] = "This assessment hasn't been sized yet.";
                return RedirectToAction("Details", "Assessment", new { id = assessmentId });
            }

            var order = SizingService.ApplicableConfigurations(true).ToList();
            results = results.OrderBy(r => order.IndexOf(r.ConfigurationType)).ToList();
            var first = results[0];
            var snapshot = SizingRunService.ReadSnapshot(first.ParametersSnapshot);
            if (snapshot == null) return UnreadableResults(assessmentId);
            var lifeYears = (int)(snapshot
                .FirstOrDefault(s => s.Key == ParameterKeys.SystemLifeYears)?.Value ?? first.Projections.Count);

            // BR-08 and the recommendation compare the setups' paybacks (FinancialService rules).
            var summaries = results.Select(r => new SetupSummary
            {
                Configuration = r.ConfigurationType,
                PaybackYear = r.PaybackYear,
                TotalCost = r.TotalCost,
                FinalPosition = r.Projections.OrderBy(p => p.Year).LastOrDefault()?.CumulativePosition ?? -r.TotalCost
            }).ToList();
            var completeSetups = summaries.Where((_, index) => results[index].HasRequiredComponents()).ToList();
            var gridTiedPayback = completeSetups.FirstOrDefault(s => s.Configuration == ConfigurationType.GridTied)?.PaybackYear;
            var recommendation = completeSetups.Count == 0
                ? null
                : _finance.Recommend(assessment.HasGridConnection, assessment.BrownoutFrequency, completeSetups);

            var model = new ComparisonPageViewModel
            {
                AssessmentId = assessment.Id,
                Name = assessment.Name,
                IsOwner = assessment.UserId == userId && User.IsInRole(AppRoles.Owner),
                IsOutdated = assessment.Status == AssessmentStatus.Outdated,
                HasUpdatedEquipmentPrices = results.Any(EquipmentPriceChanged),
                HasGridConnection = assessment.HasGridConnection,
                ComputedAt = first.ComputedAt,
                ChosenSetup = assessment.ConfigurationType,
                RecommendedSetup = recommendation?.Configuration,
                RecommendationReason = recommendation?.Reason ?? "The catalog couldn't provide all the required equipment for any setup.",
                RateUtilityName = first.RateUtilityName,
                RetailRatePerKwh = first.RetailRatePerKwh,
                ExportCreditPerKwh = first.ExportCreditPerKwh,
                SystemLifeYears = lifeYears,
                Assumptions = snapshot.Select(s => new AssumptionRowViewModel
                {
                    Key = s.Key,
                    Value = s.Value,
                    Unit = s.Unit,
                    Description = s.Description
                }).ToList(),
                Setups = results.Select((r, i) => new SetupFinanceViewModel
                {
                    Configuration = r.ConfigurationType,
                    PanelSummary = $"{r.PanelCount} × {Label(r.PanelComponent)}",
                    BatterySummary = r.BatteryComponent == null ? null : $"{r.BatteryCount} × {Label(r.BatteryComponent)}",
                    InverterSummary = r.InverterComponent == null ? null : $"1 × {Label(r.InverterComponent)}",
                    EquipmentCost = r.EquipmentCost,
                    PriceSources = SizingRunService.ReadPriceSources(r.PriceSourcesSnapshot),
                    InstallationCost = r.InstallationCost,
                    TotalCost = r.TotalCost,
                    HasSavings = r.HasSavings,
                    FirstYearSavings = r.FirstYearSavings,
                    PaybackYear = r.PaybackYear,
                    FinalPosition = summaries[i].FinalPosition,
                    FirstYearGenerationKwh = r.FirstYearGenerationKwh,
                    FirstYearSelfConsumedKwh = r.FirstYearSelfConsumedKwh,
                    FirstYearExportedKwh = r.FirstYearExportedKwh,
                    HasRequiredComponents = r.HasRequiredComponents(),
                    NotJustifiedReason = r.HasRequiredComponents()
                        ? _finance.BatteryNotJustifiedReason(summaries[i], gridTiedPayback, assessment.HasGridConnection, lifeYears)
                        : null,
                    IsRecommended = r.ConfigurationType == recommendation?.Configuration,
                    IsChosen = r.ConfigurationType == assessment.ConfigurationType,
                    Years = r.Projections.OrderBy(p => p.Year).Select(p => new ProjectionRowViewModel
                    {
                        Year = p.Year,
                        GenerationKwh = p.GenerationKwh,
                        Savings = p.Savings,
                        Costs = p.Costs,
                        CumulativePosition = p.CumulativePosition
                    }).ToList()
                }).ToList()
            };

            return View(report ? "Report" : "Compare", model);
        }

        // POST /sizing/choose/5 - the owner picks the setup they want (SRS-FR-04).
        [HttpPost("choose/{assessmentId:int}")]
        [Authorize(Roles = AppRoles.Owner)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Choose([FromRoute] int assessmentId, ConfigurationType configuration)
        {
            var assessment = await _access.FindOwnedAsync(assessmentId, CurrentUserId);
            if (assessment == null)
            {
                return NotFound();
            }

            // Only a setup that was actually sized for this place can be chosen
            // (an unknown value fails model binding and is refused too).
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }
            var result = await _context.SizingResults.AsNoTracking()
                .FirstOrDefaultAsync(r => r.AssessmentId == assessmentId && r.ConfigurationType == configuration);
            if (assessment.Status != AssessmentStatus.Computed || result == null || !result.HasRequiredComponents())
            {
                TempData["CompareError"] = "Size the assessment again and choose a setup with all required equipment.";
                return RedirectToAction(nameof(Compare), new { assessmentId });
            }

            assessment.ConfigurationType = configuration;
            assessment.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SizingMessage"] = $"You chose {configuration.GetDisplayName().ToLowerInvariant()}.";
            return RedirectToAction(nameof(Compare), new { assessmentId });
        }

        private IActionResult UnreadableResults(int assessmentId)
        {
            TempData["SizingErrors"] = "SolarFit couldn't read the saved assumptions. Run sizing again to refresh them, or ask the assessment owner to do so.";
            return RedirectToAction("Details", "Assessment", new { id = assessmentId });
        }

        private bool EquipmentPriceChanged(SizingResult result)
        {
            return result.EquipmentCost != _finance.EquipmentCost(new FinancialRequest
            {
                Panel = result.PanelComponent,
                PanelCount = result.PanelCount,
                Battery = result.BatteryComponent,
                BatteryCount = result.BatteryCount,
                Inverter = result.InverterComponent
            });
        }

        private async Task FillComponentOptionsAsync(ComponentChoiceViewModel model)
        {
            var components = await _context.Components
                .Where(c => c.Type != ComponentType.Inverter &&
                    (c.IsActive || c.Id == model.SelectedPanelId || c.Id == model.SelectedBatteryId))
                .OrderBy(c => c.Brand).ThenBy(c => c.Model)
                .AsNoTracking()
                .ToListAsync();

            model.PanelOptions = components.Where(c => c.Type == ComponentType.Panel)
                .Select(c => new SelectListItem($"{Label(c)} - {c.RatingValue:N0} Wp, {c.UnitPrice:C0}", c.Id.ToString()))
                .ToList();
            model.BatteryOptions = components.Where(c => c.Type == ComponentType.Battery)
                .Select(c => new SelectListItem(
                    $"{Label(c)} - {c.Chemistry?.GetDisplayName()}, {c.RatingValue:N0} Wh, {c.UnitPrice:C0}", c.Id.ToString()))
                .ToList();
        }

        private static string Label(Component? c) => c == null ? "(none)" : $"{c.Brand} {c.Model}";
    }
}
