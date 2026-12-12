using SolarFit.Models;

namespace SolarFit.Services
{
    // Every engineering value the sizing formulas need, read from SystemParameter rows.
    // The service receives this object instead of reading the database, so unit tests can
    // pass known values and check the results against hand calculations.
    public class SizingParameters
    {
        public double PeakSunHours { get; init; }
        public double PerformanceRatio { get; init; }
        public double SimultaneityFactor { get; init; }
        public double InverterSafetyMargin { get; init; }
        public double SurgeFactor { get; init; }
        public double DaysOfAutonomy { get; init; }
        public double DoDLeadAcid { get; init; }
        public double DoDLiFePO4 { get; init; }
        public double BatteryEfficiency { get; init; }
        public double InverterEfficiency { get; init; }
        public double SystemVoltage { get; init; }
        public double SystemLifeYears { get; init; }

        public static readonly string[] RequiredKeys =
        {
            ParameterKeys.PeakSunHours, ParameterKeys.PerformanceRatio, ParameterKeys.SimultaneityFactor,
            ParameterKeys.InverterSafetyMargin, ParameterKeys.SurgeFactor, ParameterKeys.DaysOfAutonomy,
            ParameterKeys.DoDLeadAcid, ParameterKeys.DoDLiFePO4, ParameterKeys.BatteryEfficiency,
            ParameterKeys.InverterEfficiency, ParameterKeys.SystemVoltage, ParameterKeys.SystemLifeYears
        };

        // Builds the object from Key -> Value pairs; fails with the list of any missing keys.
        public static SizingParameters FromValues(IReadOnlyDictionary<string, decimal> values)
        {
            var missing = RequiredKeys.Where(k => !values.ContainsKey(k)).ToList();
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "These system parameters are missing and must be added by an administrator: " +
                    string.Join(", ", missing) + ".");
            }

            double Value(string key) => (double)values[key];

            return new SizingParameters
            {
                PeakSunHours = Value(ParameterKeys.PeakSunHours),
                PerformanceRatio = Value(ParameterKeys.PerformanceRatio),
                SimultaneityFactor = Value(ParameterKeys.SimultaneityFactor),
                InverterSafetyMargin = Value(ParameterKeys.InverterSafetyMargin),
                SurgeFactor = Value(ParameterKeys.SurgeFactor),
                DaysOfAutonomy = Value(ParameterKeys.DaysOfAutonomy),
                DoDLeadAcid = Value(ParameterKeys.DoDLeadAcid),
                DoDLiFePO4 = Value(ParameterKeys.DoDLiFePO4),
                BatteryEfficiency = Value(ParameterKeys.BatteryEfficiency),
                InverterEfficiency = Value(ParameterKeys.InverterEfficiency),
                SystemVoltage = Value(ParameterKeys.SystemVoltage),
                SystemLifeYears = Value(ParameterKeys.SystemLifeYears)
            };
        }

        // "DoD is chosen by the selected battery chemistry." A battery with no chemistry recorded
        // is treated as lead-acid, the more cautious (smaller) depth of discharge.
        public double DepthOfDischargeFor(BatteryChemistry? chemistry)
        {
            return chemistry == BatteryChemistry.LiFePO4 ? DoDLiFePO4 : DoDLeadAcid;
        }
    }

    // What to size: one setup, the owner's appliances, and the catalog items to choose from.
    public class SizingRequest
    {
        public ConfigurationType Configuration { get; init; }
        public IReadOnlyList<ApplianceEntry> Appliances { get; init; } = Array.Empty<ApplianceEntry>();
        public double BackupHours { get; init; }
        public SizingParameters Parameters { get; init; } = new();
        public IReadOnlyList<Component> Panels { get; init; } = Array.Empty<Component>();
        public IReadOnlyList<Component> Batteries { get; init; } = Array.Empty<Component>();
        public IReadOnlyList<Component> Inverters { get; init; } = Array.Empty<Component>();

        // The owner's own choice from "Change components"; null lets SolarFit pick.
        public int? PreferredPanelId { get; init; }
        public int? PreferredBatteryId { get; init; }
    }

    // The sizing of one setup, including the numbers behind each choice so the results page
    // can explain them.
    public class SizingOutcome
    {
        public ConfigurationType Configuration { get; init; }

        // False when the setup doesn't make sense for this place (see NotApplicableReason).
        public bool IsApplicable { get; init; } = true;
        public string? NotApplicableReason { get; init; }

        public double DailyEnergyWh { get; init; }
        public double NightEnergyWh { get; init; }
        public double PeakDemandW { get; init; }
        public double LargestMotorW { get; init; }

        public double ArrayWp { get; init; }
        public Component? Panel { get; init; }
        public int PanelCount { get; init; }
        public double InstalledArrayWp { get; init; }

        public double EssentialLoadW { get; init; }
        public double BackupHours { get; init; }
        public double DepthOfDischarge { get; init; }
        public double BatteryWh { get; init; }
        public double BatteryAh { get; init; }
        public Component? Battery { get; init; }
        public int BatteryCount { get; init; }
        public double InstalledBatteryWh { get; init; }

        public double InverterW { get; init; }
        public Component? Inverter { get; init; }

        public List<string> Warnings { get; init; } = new();
    }

    // One electricity bill compared with the encoded load profile.
    public class BillComparison
    {
        public DateTime Month { get; init; }
        public double BilledKwh { get; init; }
        public double ComputedKwh { get; init; }
        public double DeviationPercent { get; init; }
        public bool ExceedsThreshold { get; init; }
    }

    // One SystemParameter as it was at computation time; SizingResult.ParametersSnapshot
    // stores a JSON list of these.
    public sealed record EquipmentPriceSource(string ComponentName, decimal UnitPrice, string? SupplierName, DateTime? QuoteDate, string? SourceReference);

    public class ParameterSnapshotItem
    {
        public string Key { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public string Unit { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}
