using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;

namespace SolarFit.Services
{
    // Runs a sizing for one assessment: loads what SizingService needs from the database,
    // sizes every setup that applies, and saves the results. SizingService does the maths;
    // this class only gathers inputs and stores outputs.
    public class SizingRunService
    {
        private readonly SolarFitContext _context;
        private readonly ISizingService _sizing;

        public SizingRunService(SolarFitContext context, ISizingService sizing)
        {
            _context = context;
            _sizing = sizing;
        }

        // Returns the problems that stopped the sizing, or an empty list when results were saved.
        public async Task<List<string>> RunAsync(int assessmentId)
        {
            var assessment = await _context.Assessments
                .Include(a => a.Appliances)
                .FirstAsync(a => a.Id == assessmentId);
            var appliances = assessment.Appliances.ToList();

            var errors = _sizing.ValidateLoads(appliances);
            if (errors.Count > 0)
            {
                return errors;
            }

            // Parameters are read now, at computation time, so the latest administrator values apply.
            var parameterRows = await _context.SystemParameters.AsNoTracking().OrderBy(p => p.Id).ToListAsync();
            SizingParameters parameters;
            try
            {
                parameters = SizingParameters.FromValues(parameterRows.ToDictionary(p => p.Key, p => p.Value));
            }
            catch (InvalidOperationException ex)
            {
                return new List<string> { ex.Message };
            }

            // Candidates: active catalog items, plus the owner's own choices even if since deactivated.
            var components = await _context.Components.AsNoTracking()
                .Where(c => c.IsActive || c.Id == assessment.SelectedPanelId || c.Id == assessment.SelectedBatteryId)
                .ToListAsync();
            var panels = components.Where(c => c.Type == ComponentType.Panel).ToList();
            var batteries = components.Where(c => c.Type == ComponentType.Battery).ToList();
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
                    BackupHours = assessment.BackupHours,
                    Parameters = parameters,
                    Panels = panels,
                    Batteries = batteries,
                    Inverters = inverters,
                    PreferredPanelId = assessment.SelectedPanelId,
                    PreferredBatteryId = assessment.SelectedBatteryId
                }))
                .Where(o => o.IsApplicable)
                .ToList();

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
                _context.SizingResults.Add(new SizingResult
                {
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
                    ParametersSnapshot = snapshot
                });
            }

            assessment.Status = AssessmentStatus.Computed;
            await _context.SaveChangesAsync();
            return new List<string>();
        }

        // Reads a stored snapshot back into rows for the "assumptions" panel.
        public static List<ParameterSnapshotItem> ReadSnapshot(string json)
        {
            return string.IsNullOrWhiteSpace(json)
                ? new List<ParameterSnapshotItem>()
                : JsonSerializer.Deserialize<List<ParameterSnapshotItem>>(json) ?? new List<ParameterSnapshotItem>();
        }
    }
}
