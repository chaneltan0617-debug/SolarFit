using SolarFit.Models;

namespace SolarFit.Services
{
    // The parameter values the financial formulas need, read from SystemParameter rows.
    // Percent-named values are stored as percents (20 = 20%), as in the seed data.
    public class FinancialParameters
    {
        public double PeakSunHours { get; init; }
        public double PerformanceRatio { get; init; }
        public double AnnualDegradationPercent { get; init; }
        public double RateEscalationPercent { get; init; }
        public double MaintenancePercent { get; init; }
        public double InstallationCostPercent { get; init; }
        public int SystemLifeYears { get; init; }
        public double ContinuousDaytimeShare { get; init; }
        public double BatteryEfficiency { get; init; }
        public double InverterEfficiency { get; init; }

        public static readonly string[] RequiredKeys =
        {
            ParameterKeys.PeakSunHours, ParameterKeys.PerformanceRatio, ParameterKeys.AnnualDegradation,
            ParameterKeys.RateEscalation, ParameterKeys.MaintenancePercent, ParameterKeys.InstallationCostPercent,
            ParameterKeys.SystemLifeYears, ParameterKeys.ContinuousDaytimeShare, ParameterKeys.BatteryEfficiency,
            ParameterKeys.InverterEfficiency
        };

        public static FinancialParameters FromValues(IReadOnlyDictionary<string, decimal> values)
        {
            var missing = RequiredKeys.Where(k => !values.ContainsKey(k)).ToList();
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "These system parameters are missing and must be added by an administrator: " +
                    string.Join(", ", missing) + ".");
            }

            double Value(string key) => (double)values[key];

            var lifeYears = values[ParameterKeys.SystemLifeYears];
            if (lifeYears is < 1 or > 100 || lifeYears != decimal.Truncate(lifeYears))
            {
                throw new InvalidOperationException("System life must be a whole number from 1 to 100 years. Ask an administrator to review the sizing assumptions.");
            }

            return new FinancialParameters
            {
                PeakSunHours = Value(ParameterKeys.PeakSunHours),
                PerformanceRatio = Value(ParameterKeys.PerformanceRatio),
                AnnualDegradationPercent = Value(ParameterKeys.AnnualDegradation),
                RateEscalationPercent = Value(ParameterKeys.RateEscalation),
                MaintenancePercent = Value(ParameterKeys.MaintenancePercent),
                InstallationCostPercent = Value(ParameterKeys.InstallationCostPercent),
                SystemLifeYears = (int)lifeYears,
                ContinuousDaytimeShare = Value(ParameterKeys.ContinuousDaytimeShare),
                BatteryEfficiency = Value(ParameterKeys.BatteryEfficiency),
                InverterEfficiency = Value(ParameterKeys.InverterEfficiency)
            };
        }
    }

    // What to project: one sized setup, its components, the owner's load, and the rates.
    public class FinancialRequest
    {
        public ConfigurationType Configuration { get; init; }
        public bool HasGridConnection { get; init; }
        public IReadOnlyList<ApplianceEntry> Appliances { get; init; } = Array.Empty<ApplianceEntry>();

        public double InstalledArrayWp { get; init; }
        public double InstalledBatteryWh { get; init; }
        public double DepthOfDischarge { get; init; }

        public Component? Panel { get; init; }
        public int PanelCount { get; init; }
        public Component? Battery { get; init; }
        public int BatteryCount { get; init; }
        public Component? Inverter { get; init; }

        // Null when there is no grid connection (no bill to save, nothing to export).
        public decimal? RetailRatePerKwh { get; init; }
        public decimal? ExportCreditPerKwh { get; init; }

        public FinancialParameters Parameters { get; init; } = new();
    }

    // Solar energy used at home vs sent to the grid, in kWh for one year.
    public record EnergySplit(double SelfConsumedKwh, double ExportedKwh);

    public class YearProjection
    {
        public int Year { get; init; }
        public double GenerationKwh { get; init; }
        public double SelfConsumedKwh { get; init; }
        public double ExportedKwh { get; init; }
        public decimal Savings { get; init; }
        public decimal Costs { get; init; }
        public decimal CumulativePosition { get; init; }
    }

    public class FinancialOutcome
    {
        public decimal EquipmentCost { get; init; }
        public decimal InstallationCost { get; init; }
        public decimal TotalCost { get; init; }

        // False when there is no grid connection, so no electricity bill is avoided.
        public bool HasSavings { get; init; }

        public List<YearProjection> Years { get; init; } = new();

        // First year the cumulative position is above zero; null = not reached within the life.
        public int? PaybackYear { get; init; }

        public YearProjection FirstYear => Years[0];
    }

    // The per-setup figures BR-08 and the recommendation compare.
    public class SetupSummary
    {
        public ConfigurationType Configuration { get; init; }
        public int? PaybackYear { get; init; }
        public decimal FinalPosition { get; init; }
        public decimal TotalCost { get; init; }
    }

    public record Recommendation(ConfigurationType Configuration, string Reason);
}
