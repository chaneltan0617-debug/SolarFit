using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;

namespace SolarFit.Services
{
    // One setup of the landing-page example, sized and projected live.
    public record SamplePreviewSetup(SizingOutcome Sizing, FinancialOutcome Finance);

    public class SamplePreview
    {
        public double DailyEnergyWh { get; init; }
        public string UtilityName { get; init; } = string.Empty;
        public DateTime RateEffectiveDate { get; init; }
        public ConfigurationType Suggested { get; init; }
        public List<SamplePreviewSetup> Setups { get; init; } = new();
    }

    // Sizes the landing page's example home with the real services, the current catalog,
    // parameters, and electricity rate. Nothing is stored; if the data isn't complete
    // (e.g. an administrator removed every panel), it returns null and the page hides the example.
    public class SamplePreviewService
    {
        private readonly SolarFitContext _context;
        private readonly ISizingService _sizing;
        private readonly IFinancialService _finance;
        private readonly ParameterService _parameters;
        private readonly ILogger<SamplePreviewService> _logger;

        public SamplePreviewService(SolarFitContext context, ISizingService sizing, IFinancialService finance, ParameterService parameters, ILogger<SamplePreviewService> logger)
        {
            _context = context;
            _sizing = sizing;
            _finance = finance;
            _parameters = parameters;
            _logger = logger;
        }

        public async Task<SamplePreview?> BuildAsync()
        {
            try
            {
                return await BuildPreviewAsync();
            }
            catch (Exception ex) when (ex is OverflowException or InvalidOperationException)
            {
                _logger.LogWarning(ex, "The landing-page estimate could not be calculated with the current reference data.");
                return null;
            }
        }

        private async Task<SamplePreview?> BuildPreviewAsync()
        {
            var values = await _context.SystemParameters.AsNoTracking().ToDictionaryAsync(p => p.Key, p => p.Value);
            var sizingParameters = SizingParameters.FromValues(values);
            var financeParameters = FinancialParameters.FromValues(values);
            // The example household says brownouts happen "sometimes".
            var backupHours = await _parameters.GetBackupHoursAsync(BrownoutFrequency.Sometimes);

            // The sample utility's rate in force today, or any utility's if it isn't in the list.
            var rate = await _context.ElectricityRates.AsNoTracking()
                .Where(r => r.EffectiveDate <= DateTime.Today)
                .OrderByDescending(r => r.UtilityName == SeedData.SampleUtilityName)
                .ThenBy(r => r.UtilityName)
                .ThenByDescending(r => r.EffectiveDate)
                .ThenByDescending(r => r.Id)
                .FirstOrDefaultAsync();

            var components = await _context.Components.AsNoTracking().Where(c => c.IsActive).ToListAsync();
            var panels = components.Where(c => c.Type == ComponentType.Panel).ToList();
            if (rate == null || panels.Count == 0)
            {
                return null;
            }

            var appliances = SeedData.SampleHome();
            var setups = new List<SamplePreviewSetup>();
            foreach (var configuration in SizingService.ApplicableConfigurations(true))
            {
                var sizing = _sizing.Size(new SizingRequest
                {
                    Configuration = configuration,
                    Appliances = appliances,
                    BackupHours = backupHours,
                    Parameters = sizingParameters,
                    Panels = panels,
                    Batteries = components.Where(c => c.Type == ComponentType.Battery).ToList(),
                    Inverters = components.Where(c => c.Type == ComponentType.Inverter).ToList()
                });
                if (!sizing.IsApplicable || sizing.Panel == null || sizing.Inverter == null ||
                    (configuration != ConfigurationType.GridTied && sizing.Battery == null))
                {
                    continue;
                }

                var finance = _finance.Project(new FinancialRequest
                {
                    Configuration = configuration,
                    HasGridConnection = true,
                    Appliances = appliances,
                    InstalledArrayWp = sizing.InstalledArrayWp,
                    InstalledBatteryWh = sizing.InstalledBatteryWh,
                    DepthOfDischarge = sizing.DepthOfDischarge,
                    Panel = sizing.Panel,
                    PanelCount = sizing.PanelCount,
                    Battery = sizing.Battery,
                    BatteryCount = sizing.BatteryCount,
                    Inverter = sizing.Inverter,
                    RetailRatePerKwh = rate.RetailRatePerKwh,
                    ExportCreditPerKwh = rate.ExportCreditPerKwh,
                    Parameters = financeParameters
                });
                setups.Add(new SamplePreviewSetup(sizing, finance));
            }

            if (setups.Count == 0)
            {
                return null;
            }

            var summaries = setups.Select(s => new SetupSummary
            {
                Configuration = s.Sizing.Configuration,
                PaybackYear = s.Finance.PaybackYear,
                TotalCost = s.Finance.TotalCost,
                FinalPosition = s.Finance.Years.Last().CumulativePosition
            }).ToList();

            return new SamplePreview
            {
                DailyEnergyWh = setups[0].Sizing.DailyEnergyWh,
                UtilityName = rate.UtilityName,
                RateEffectiveDate = rate.EffectiveDate,
                Suggested = _finance.Recommend(true, BrownoutFrequency.Sometimes, summaries).Configuration,
                Setups = setups
            };
        }
    }
}
