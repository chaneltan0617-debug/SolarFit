using System.Data;
using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;

namespace SolarFit.Services
{
    // Runs a sizing for one assessment: loads what the services need from the database, sizes
    // every setup that applies, projects its costs and savings, and saves the results.
    // SizingService and FinancialService do the maths; this class only gathers and stores.
    public class SizingRunService
    {
        private readonly SolarFitContext _context;
        private readonly ISizingService _sizing;
        private readonly IFinancialService _finance;
        private readonly ILogger<SizingRunService> _logger;

        public SizingRunService(SolarFitContext context, ISizingService sizing, IFinancialService finance, ILogger<SizingRunService> logger)
        {
            _context = context;
            _sizing = sizing;
            _finance = finance;
            _logger = logger;
        }

        // Returns the problems that stopped the sizing, or an empty list when results were saved.
        public async Task<List<string>> RunAsync(int assessmentId, string ownerId, (int? PanelId, int? BatteryId)? choices = null)
        {
            try
            {
                // Read the inputs and replace the results in the same transaction.
                await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var errors = await SaveResultsAsync(assessmentId, ownerId, choices);
                if (errors.Count == 0)
                {
                    await transaction.CommitAsync();
                }
                return errors;
            }
            catch (OverflowException ex)
            {
                _logger.LogWarning(ex, "Sizing inputs exceeded the calculation range for assessment {AssessmentId}.", assessmentId);
                return new List<string> { "The appliance loads or pricing assumptions produced values outside the supported range. Check your appliance entries and ask an administrator to review the reference values." };
            }
            catch (Exception ex) when (ex is DbException or DbUpdateException)
            {
                _logger.LogError(ex, "Could not save sizing results for assessment {AssessmentId}.", assessmentId);
                return new List<string> { "SolarFit couldn't save the new results. Open the assessment and try sizing again. If this repeats, ask an administrator to review it." };
            }
        }

        private async Task<List<string>> SaveResultsAsync(int assessmentId, string ownerId, (int? PanelId, int? BatteryId)? choices)
        {
            var assessment = await _context.Assessments
                .Include(a => a.Appliances)
                .FirstOrDefaultAsync(a => a.Id == assessmentId && a.UserId == ownerId);
            if (assessment == null)
            {
                return new List<string> { "This assessment is no longer available." };
            }
            var appliances = assessment.Appliances.ToList();

            var errors = _sizing.ValidateLoads(appliances);
            if (errors.Count > 0)
            {
                return errors;
            }

            // Parameters are read now, at computation time, so the latest administrator values apply.
            var parameterRows = await _context.SystemParameters.AsNoTracking().OrderBy(p => p.Id).ToListAsync();
            var values = parameterRows.ToDictionary(p => p.Key, p => p.Value);
            SizingParameters parameters;
            FinancialParameters financeParameters;
            double backupHours = 0;
            try
            {
                parameters = SizingParameters.FromValues(values);
                financeParameters = FinancialParameters.FromValues(values);
                var backupKey = assessment.HasGridConnection ? ParameterService.BackupHoursKey(assessment.BrownoutFrequency) : null;
                if (backupKey != null)
                {
                    if (!values.TryGetValue(backupKey, out var hours))
                    {
                        return new List<string> { $"The sizing assumption '{backupKey}' is missing. Ask an administrator to restore it." };
                    }
                    backupHours = (double)hours;
                }
            }
            catch (InvalidOperationException ex)
            {
                return new List<string> { ex.Message };
            }

            // The utility's rate in force today (the newest one that has taken effect).
            ElectricityRate? rate = null;
            if (assessment.HasGridConnection)
            {
                rate = await _context.ElectricityRates.AsNoTracking()
                    .Where(r => r.UtilityName == assessment.UtilityName && r.EffectiveDate <= DateTime.Today)
                    .OrderByDescending(r => r.EffectiveDate)
                    .ThenByDescending(r => r.Id)
                    .FirstOrDefaultAsync();
                if (rate == null)
                {
                    return new List<string>
                    {
                        $"There is no electricity rate in force for {assessment.UtilityName}. An administrator needs to add one first."
                    };
                }
            }

            // Candidates: active catalog items, plus the owner's own choices even if since deactivated.
            var components = await _context.Components.AsNoTracking()
                .Where(c => c.IsActive || c.Id == assessment.SelectedPanelId || c.Id == assessment.SelectedBatteryId)
                .ToListAsync();
            if (choices is { } selection)
            {
                if ((selection.PanelId is int panelId && !components.Any(c => c.Id == panelId && c.Type == ComponentType.Panel)) ||
                    (selection.BatteryId is int batteryId && !components.Any(c => c.Id == batteryId && c.Type == ComponentType.Battery)))
                {
                    return new List<string> { "A selected component is unavailable. Choose a different model and try again." };
                }
                assessment.SelectedPanelId = selection.PanelId;
                assessment.SelectedBatteryId = selection.BatteryId;
            }
            var panels = components.Where(c => c.Type == ComponentType.Panel && (c.IsActive || c.Id == assessment.SelectedPanelId)).ToList();
            var batteries = components.Where(c => c.Type == ComponentType.Battery && (c.IsActive || c.Id == assessment.SelectedBatteryId)).ToList();
            var inverters = components.Where(c => c.Type == ComponentType.Inverter && c.IsActive).ToList();

            if (panels.Count == 0)
            {
                return new List<string> { "The catalog has no active solar panels. An administrator needs to add one first." };
            }

            var outcomes = SizingService.ApplicableConfigurations(assessment.HasGridConnection)
                .Select(configuration => _sizing.Size(new SizingRequest
                {
                    Configuration = configuration,
                    Appliances = appliances,
                    BackupHours = backupHours,
                    Parameters = parameters,
                    Panels = panels,
                    Batteries = batteries,
                    Inverters = inverters,
                    PreferredPanelId = assessment.SelectedPanelId,
                    PreferredBatteryId = assessment.SelectedBatteryId
                }))
                .Where(o => o.IsApplicable)
                .ToList();

            var selectedIds = outcomes.SelectMany(o => new[] { o.Panel?.Id, o.Battery?.Id, o.Inverter?.Id })
                .OfType<int>().Distinct().ToArray();
            var sources = await _context.Components.AsNoTracking().Where(c => selectedIds.Contains(c.Id))
                .Select(c => new
                {
                    c.Id, c.Brand, c.Model, c.UnitPrice,
                    History = c.PriceHistory.Where(p => p.UnitPrice == c.UnitPrice)
                        .OrderByDescending(p => p.EffectiveDate).ThenByDescending(p => p.Id).FirstOrDefault()
                })
                .ToDictionaryAsync(c => c.Id, c => new EquipmentPriceSource($"{c.Brand} {c.Model}", c.UnitPrice,
                    c.History?.SupplierName, c.History?.QuoteDate, c.History?.SourceReference));

            // Only the latest results are kept; their projections are removed by cascade delete.
            var old = await _context.SizingResults.Where(r => r.AssessmentId == assessmentId).ToListAsync();
            _context.SizingResults.RemoveRange(old);

            var snapshot = JsonSerializer.Serialize(parameterRows.Select(p => new ParameterSnapshotItem
            {
                Key = p.Key,
                Value = p.Value,
                Unit = p.Unit,
                Description = p.Description
            }));
            var computedAt = DateTime.Now;

            foreach (var o in outcomes)
            {
                // Cost, savings, and payback over the system life for this setup.
                var finance = _finance.Project(new FinancialRequest
                {
                    Configuration = o.Configuration,
                    HasGridConnection = assessment.HasGridConnection,
                    Appliances = appliances,
                    InstalledArrayWp = o.InstalledArrayWp,
                    InstalledBatteryWh = o.InstalledBatteryWh,
                    DepthOfDischarge = o.DepthOfDischarge,
                    Panel = o.Panel,
                    PanelCount = o.PanelCount,
                    Battery = o.Battery,
                    BatteryCount = o.BatteryCount,
                    Inverter = o.Inverter,
                    RetailRatePerKwh = rate?.RetailRatePerKwh,
                    ExportCreditPerKwh = rate?.ExportCreditPerKwh,
                    Parameters = financeParameters
                });

                _context.SizingResults.Add(new SizingResult
                {
                    EquipmentCost = finance.EquipmentCost,
                    InstallationCost = finance.InstallationCost,
                    TotalCost = finance.TotalCost,
                    HasSavings = finance.HasSavings,
                    FirstYearSavings = finance.FirstYear.Savings,
                    PaybackYear = finance.PaybackYear,
                    FirstYearGenerationKwh = finance.FirstYear.GenerationKwh,
                    FirstYearSelfConsumedKwh = finance.FirstYear.SelfConsumedKwh,
                    FirstYearExportedKwh = finance.FirstYear.ExportedKwh,
                    RateUtilityName = rate?.UtilityName,
                    RetailRatePerKwh = rate?.RetailRatePerKwh,
                    ExportCreditPerKwh = rate?.ExportCreditPerKwh,
                    Projections = finance.Years.Select(y => new FinancialProjection
                    {
                        Year = y.Year,
                        GenerationKwh = y.GenerationKwh,
                        Savings = y.Savings,
                        Costs = y.Costs,
                        CumulativePosition = y.CumulativePosition
                    }).ToList(),
                    AssessmentId = assessmentId,
                    ConfigurationType = o.Configuration,
                    DailyEnergyWh = o.DailyEnergyWh,
                    PeakDemandW = o.PeakDemandW,
                    NightEnergyWh = o.NightEnergyWh,
                    ArrayWp = o.ArrayWp,
                    PanelCount = o.PanelCount,
                    BatteryWh = o.BatteryWh,
                    BatteryAh = o.BatteryAh,
                    InverterW = o.InverterW,
                    PanelComponentId = o.Panel?.Id,
                    BatteryComponentId = o.Battery?.Id,
                    BatteryCount = o.BatteryCount,
                    InverterComponentId = o.Inverter?.Id,
                    InstalledArrayWp = o.InstalledArrayWp,
                    InstalledBatteryWh = o.InstalledBatteryWh,
                    LargestMotorW = o.LargestMotorW,
                    EssentialLoadW = o.EssentialLoadW,
                    BackupHours = o.BackupHours,
                    DepthOfDischarge = o.DepthOfDischarge,
                    Warnings = o.Warnings.Count == 0 ? null : string.Join("\n", o.Warnings),
                    ComputedAt = computedAt,
                    ParametersSnapshot = snapshot,
                    PriceSourcesSnapshot = JsonSerializer.Serialize(new[] { o.Panel?.Id, o.BatteryCount > 0 ? o.Battery?.Id : null, o.Inverter?.Id }
                        .OfType<int>().Select(id => sources[id]))
                });
            }

            assessment.BackupHours = backupHours;
            if (assessment.ConfigurationType is { } chosen && outcomes.All(o => o.Configuration != chosen))
            {
                assessment.ConfigurationType = null;
            }
            assessment.Status = AssessmentStatus.Computed;
            assessment.UpdatedAt = computedAt;
            await _context.SaveChangesAsync();
            return new List<string>();
        }

        public static IReadOnlyList<EquipmentPriceSource> ReadPriceSources(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Array.Empty<EquipmentPriceSource>();
            try
            {
                return JsonSerializer.Deserialize<EquipmentPriceSource[]>(json) ?? Array.Empty<EquipmentPriceSource>();
            }
            catch (JsonException)
            {
                return Array.Empty<EquipmentPriceSource>();
            }
        }

        // Reads a stored snapshot back into rows for the "assumptions" panel.
        public static List<ParameterSnapshotItem>? ReadSnapshot(string json)
        {
            try
            {
                return string.IsNullOrWhiteSpace(json)
                    ? new List<ParameterSnapshotItem>()
                    : JsonSerializer.Deserialize<List<ParameterSnapshotItem>>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
