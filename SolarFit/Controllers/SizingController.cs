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
        public async Task<IActionResult> Compute([FromRoute] int assessmentId)
        {
            if (await _access.FindOwnedAsync(assessmentId, CurrentUserId) == null)
            {
                return NotFound();
            }

            var errors = await _runner.RunAsync(assessmentId);
            if (errors.Count > 0)
            {
                // Shown on the Details page, where the owner can fix the appliance list.
                TempData["SizingErrors"] = string.Join("\n", errors);
                return RedirectToAction("Details", "Assessment", new { id = assessmentId });
            }

            return RedirectToAction(nameof(Result), new { assessmentId });
        }

        // GET /sizing/result/5
        [HttpGet("result/{assessmentId:int}")]
        public async Task<IActionResult> Result(int assessmentId)
        {
            var userId = CurrentUserId;
            if (!await _access.CanViewAsync(assessmentId, userId))
            {
                return NotFound();
            }

            var assessment = await _context.Assessments
                .Include(a => a.Appliances)
                .Include(a => a.BillRecords)
                .AsNoTracking()
                .FirstAsync(a => a.Id == assessmentId);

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
            decimal Assumption(string key) => snapshot.FirstOrDefault(s => s.Key == key)?.Value ?? 0;

            var model = new SizingResultPageViewModel
            {
                AssessmentId = assessment.Id,
                Name = assessment.Name,
                IsOwner = assessment.UserId == userId,
                IsOutdated = assessment.Status == AssessmentStatus.Outdated,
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
            var assessment = await _access.FindOwnedAsync(assessmentId, CurrentUserId);
            if (assessment == null)
            {
                return NotFound();
            }

            // The posted IDs must be real panels / batteries (blank means "let SolarFit choose").
            if ((model.SelectedPanelId != null && !await IsTypeAsync(model.SelectedPanelId.Value, ComponentType.Panel)) ||
                (model.SelectedBatteryId != null && !await IsTypeAsync(model.SelectedBatteryId.Value, ComponentType.Battery)))
            {
                return BadRequest();
            }

            assessment.SelectedPanelId = model.SelectedPanelId;
            assessment.SelectedBatteryId = model.SelectedBatteryId;
            await _context.SaveChangesAsync();

            var errors = await _runner.RunAsync(assessmentId);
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
        public async Task<IActionResult> Compare(int assessmentId)
        {
            var userId = CurrentUserId;
            if (!await _access.CanViewAsync(assessmentId, userId))
            {
                return NotFound();
            }

            var assessment = await _context.Assessments.AsNoTracking().FirstAsync(a => a.Id == assessmentId);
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
            var lifeYears = (int)(SizingRunService.ReadSnapshot(first.ParametersSnapshot)
                .FirstOrDefault(s => s.Key == ParameterKeys.SystemLifeYears)?.Value ?? 0);

            // BR-08 and the recommendation compare the setups' paybacks (FinancialService rules).
            var summaries = results.Select(r => new SetupSummary
            {
                Configuration = r.ConfigurationType,
                PaybackYear = r.PaybackYear,
                TotalCost = r.TotalCost,
                FinalPosition = r.Projections.OrderBy(p => p.Year).LastOrDefault()?.CumulativePosition ?? -r.TotalCost
            }).ToList();
            var gridTiedPayback = summaries.FirstOrDefault(s => s.Configuration == ConfigurationType.GridTied)?.PaybackYear;
            var recommendation = _finance.Recommend(assessment.HasGridConnection, assessment.BrownoutFrequency, summaries);

            var model = new ComparisonPageViewModel
            {
                AssessmentId = assessment.Id,
                Name = assessment.Name,
                IsOwner = assessment.UserId == userId,
                IsOutdated = assessment.Status == AssessmentStatus.Outdated,
                HasGridConnection = assessment.HasGridConnection,
                ComputedAt = first.ComputedAt,
                ChosenSetup = assessment.ConfigurationType,
                RecommendedSetup = recommendation.Configuration,
                RecommendationReason = recommendation.Reason,
                RateUtilityName = first.RateUtilityName,
                RetailRatePerKwh = first.RetailRatePerKwh,
                ExportCreditPerKwh = first.ExportCreditPerKwh,
                SystemLifeYears = lifeYears,
                Setups = results.Select((r, i) => new SetupFinanceViewModel
                {
                    Configuration = r.ConfigurationType,
                    PanelSummary = $"{r.PanelCount} × {Label(r.PanelComponent)}",
                    BatterySummary = r.BatteryComponent == null ? null : $"{r.BatteryCount} × {Label(r.BatteryComponent)}",
                    InverterSummary = r.InverterComponent == null ? null : $"1 × {Label(r.InverterComponent)}",
                    EquipmentCost = r.EquipmentCost,
                    InstallationCost = r.InstallationCost,
                    TotalCost = r.TotalCost,
                    HasSavings = r.HasSavings,
                    FirstYearSavings = r.FirstYearSavings,
                    PaybackYear = r.PaybackYear,
                    FinalPosition = summaries[i].FinalPosition,
                    FirstYearGenerationKwh = r.FirstYearGenerationKwh,
                    FirstYearSelfConsumedKwh = r.FirstYearSelfConsumedKwh,
                    FirstYearExportedKwh = r.FirstYearExportedKwh,
                    NotJustifiedReason = _finance.BatteryNotJustifiedReason(summaries[i], gridTiedPayback, assessment.HasGridConnection, lifeYears),
                    IsRecommended = r.ConfigurationType == recommendation.Configuration,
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

            return View(model);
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
            if (!ModelState.IsValid ||
                !await _context.SizingResults.AnyAsync(r => r.AssessmentId == assessmentId && r.ConfigurationType == configuration))
            {
                return BadRequest();
            }

            assessment.ConfigurationType = configuration;
            assessment.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SizingMessage"] = $"You chose {configuration.GetDisplayName().ToLowerInvariant()}.";
            return RedirectToAction(nameof(Compare), new { assessmentId });
        }

        private async Task<bool> IsTypeAsync(int componentId, ComponentType type)
        {
            return await _context.Components.AnyAsync(c => c.Id == componentId && c.Type == type);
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
