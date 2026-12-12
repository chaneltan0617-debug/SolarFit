using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using SolarFit.Models;
using SolarFit.Services;

namespace SolarFit.ViewModels
{
    // The sizing results page: the load summary, one card per setup, bill checks, the
    // "change components" form, and every parameter that was used (SRS-FR-07).
    public class SizingResultPageViewModel
    {
        public int AssessmentId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsOwner { get; set; }
        public bool IsOutdated { get; set; }
        public bool HasUpdatedEquipmentPrices { get; set; }
        public bool HasGridConnection { get; set; }
        public DateTime ComputedAt { get; set; }

        public double DailyEnergyWh { get; set; }
        public double NightEnergyWh { get; set; }
        public double PeakDemandW { get; set; }

        public List<SetupResultViewModel> Setups { get; set; } = new();
        public List<string> NotSizedNotes { get; set; } = new();
        public List<BillCheckViewModel> BillChecks { get; set; } = new();
        public decimal BillThresholdPercent { get; set; }
        public List<AssumptionRowViewModel> Assumptions { get; set; } = new();

        // The electricity rate in force when the system was sized (null without a grid connection).
        public string? RateUtilityName { get; set; }
        public decimal? RetailRatePerKwh { get; set; }
        public decimal? ExportCreditPerKwh { get; set; }
        public ComponentChoiceViewModel ComponentChoice { get; set; } = new();

        // Wh -> kWh for display.
        public double DailyEnergyKwh => DailyEnergyWh / 1000;
        public double NightEnergyKwh => NightEnergyWh / 1000;
    }

    // One setup (grid-tied, hybrid, or off-grid) with the reasons behind each component.
    public class SetupResultViewModel
    {
        public ConfigurationType Configuration { get; set; }

        public string PanelLabel { get; set; } = string.Empty;
        public int PanelCount { get; set; }
        public double ArrayWp { get; set; }
        public double InstalledArrayWp { get; set; }

        public bool HasBattery => Configuration != ConfigurationType.GridTied;
        public string? BatteryLabel { get; set; }
        public string? BatteryChemistry { get; set; }
        public int BatteryCount { get; set; }
        public double BatteryWh { get; set; }
        public double BatteryAh { get; set; }
        public double InstalledBatteryWh { get; set; }
        public double DepthOfDischarge { get; set; }
        public double EssentialLoadW { get; set; }
        public double BackupHours { get; set; }

        public string? InverterLabel { get; set; }
        public double InverterRatingW { get; set; }
        public double InverterW { get; set; }
        public double LargestMotorW { get; set; }

        public List<string> Warnings { get; set; } = new();

        // Values from the parameter snapshot that the explanations quote.
        public double PeakSunHours { get; set; }
        public double PerformanceRatio { get; set; }
        public double DaysOfAutonomy { get; set; }
        public double SystemVoltage { get; set; }
        public double InverterSafetyMargin { get; set; }
        public double SurgeFactor { get; set; }

        // Unit conversions for display only.
        public double ArrayKwp => ArrayWp / 1000;
        public double InstalledArrayKwp => InstalledArrayWp / 1000;
        public double BatteryKwh => BatteryWh / 1000;
        public double InstalledBatteryKwh => InstalledBatteryWh / 1000;
        public double InverterRatingKw => InverterRatingW / 1000;
    }

    public class BillCheckViewModel
    {
        public DateTime Month { get; set; }
        public double BilledKwh { get; set; }
        public double ComputedKwh { get; set; }
        public double DeviationPercent { get; set; }
        public bool ExceedsThreshold { get; set; }
        public bool ProfileIsHigher => ComputedKwh > BilledKwh;
    }

    public class AssumptionRowViewModel
    {
        public string Key { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public string Unit { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    // The Compare page (SRS-FR-09): the setups side by side with cost, savings, and payback,
    // SolarFit's recommendation, and BR-08's "battery not financially justified" flag.
    public class ComparisonPageViewModel
    {
        public int AssessmentId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsOwner { get; set; }
        public bool IsOutdated { get; set; }
        public bool HasUpdatedEquipmentPrices { get; set; }
        public bool HasGridConnection { get; set; }
        public DateTime ComputedAt { get; set; }
        public ConfigurationType? ChosenSetup { get; set; }
        public ConfigurationType? RecommendedSetup { get; set; }
        public string RecommendationReason { get; set; } = string.Empty;
        public string? RateUtilityName { get; set; }
        public decimal? RetailRatePerKwh { get; set; }
        public decimal? ExportCreditPerKwh { get; set; }
        public int SystemLifeYears { get; set; }
        public List<AssumptionRowViewModel> Assumptions { get; set; } = new();
        public List<SetupFinanceViewModel> Setups { get; set; } = new();
    }

    public class SetupFinanceViewModel
    {
        public ConfigurationType Configuration { get; set; }
        public string PanelSummary { get; set; } = string.Empty;
        public string? BatterySummary { get; set; }
        public string? InverterSummary { get; set; }

        public decimal EquipmentCost { get; set; }
        public decimal InstallationCost { get; set; }
        public decimal TotalCost { get; set; }
        public bool HasSavings { get; set; }
        public decimal FirstYearSavings { get; set; }
        public int? PaybackYear { get; set; }
        public decimal FinalPosition { get; set; }
        public decimal FinalPositionAmount => Math.Abs(FinalPosition); // shown as "ahead/behind by"
        public double FirstYearGenerationKwh { get; set; }
        public double FirstYearSelfConsumedKwh { get; set; }
        public double FirstYearExportedKwh { get; set; }

        // BR-08: why a battery setup isn't financially justified, or null.
        public string? NotJustifiedReason { get; set; }
        public bool IsRecommended { get; set; }
        public bool HasRequiredComponents { get; set; }
        public bool IsChosen { get; set; }

        public List<ProjectionRowViewModel> Years { get; set; } = new();
        public IReadOnlyList<EquipmentPriceSource> PriceSources { get; set; } = Array.Empty<EquipmentPriceSource>();
    }

    public class ProjectionRowViewModel
    {
        public int Year { get; set; }
        public double GenerationKwh { get; set; }
        public decimal Savings { get; set; }
        public decimal Costs { get; set; }
        public decimal CumulativePosition { get; set; }
    }

    // "Change components": the owner may pick a panel or battery model; blank = SolarFit picks.
    public class ComponentChoiceViewModel
    {
        [Display(Name = "Panel model")]
        public int? SelectedPanelId { get; set; }

        [Display(Name = "Battery model")]
        public int? SelectedBatteryId { get; set; }

        [ValidateNever]
        public List<SelectListItem> PanelOptions { get; set; } = new();

        [ValidateNever]
        public List<SelectListItem> BatteryOptions { get; set; } = new();
    }
}
