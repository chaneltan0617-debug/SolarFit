using SolarFit.Models;

namespace SolarFit.ViewModels
{
    // The public landing page. Every number on it comes from the database or from a live
    // sizing of the example home; none is typed into the page.
    public class LandingViewModel
    {
        // Stats card
        public int SetupCount { get; set; }
        public int ApplianceChoices { get; set; }
        public int AssumptionCount { get; set; }
        public int? ProjectionYears { get; set; }

        // Example result card (empty when the catalog or parameters are incomplete)
        public double SampleDailyEnergyWh { get; set; }
        public double SampleDailyKwh => SampleDailyEnergyWh / 1000;
        public string? SampleUtility { get; set; }
        public DateTime? SampleRateEffectiveDate { get; set; }
        public List<LandingSetupViewModel> SampleSetups { get; set; } = new();
    }

    public class LandingSetupViewModel
    {
        public ConfigurationType Configuration { get; set; }
        public int PanelCount { get; set; }
        public int BatteryCount { get; set; }
        public decimal TotalCost { get; set; }
        public int? PaybackYear { get; set; }
        public bool IsSuggested { get; set; }

        public string PartsText =>
            $"{PanelCount} panels · " + (BatteryCount == 0 ? "no battery" : $"{BatteryCount} {(BatteryCount == 1 ? "battery" : "batteries")}");
    }
}
