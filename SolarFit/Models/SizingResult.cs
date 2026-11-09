using System.ComponentModel.DataAnnotations;

namespace SolarFit.Models
{
    // The output of one sizing computation for one configuration of an assessment.
    // Battery fields are 0 for grid-tied systems.
    public class SizingResult
    {
        public int Id { get; set; }

        public int AssessmentId { get; set; }
        public Assessment? Assessment { get; set; }

        [Display(Name = "Configuration")]
        public ConfigurationType ConfigurationType { get; set; }

        [Display(Name = "Daily Energy (Wh)")]
        public double DailyEnergyWh { get; set; }

        [Display(Name = "Peak Demand (W)")]
        public double PeakDemandW { get; set; }

        [Display(Name = "Night Energy (Wh)")]
        public double NightEnergyWh { get; set; }

        [Display(Name = "Array Size (Wp)")]
        public double ArrayWp { get; set; }

        [Display(Name = "Panels")]
        public int PanelCount { get; set; }

        [Display(Name = "Battery Capacity (Wh)")]
        public double BatteryWh { get; set; }

        [Display(Name = "Battery Capacity (Ah)")]
        public double BatteryAh { get; set; }

        [Display(Name = "Inverter Rating (W)")]
        public double InverterW { get; set; }

        // The catalog items the recommendation was rounded up to (SRS-FR-06).
        public int? PanelComponentId { get; set; }
        public Component? PanelComponent { get; set; }

        public int? BatteryComponentId { get; set; }
        public Component? BatteryComponent { get; set; }

        [Display(Name = "Battery Units")]
        public int BatteryCount { get; set; }

        public int? InverterComponentId { get; set; }
        public Component? InverterComponent { get; set; }

        // The numbers behind the recommendation, kept so the results page can explain it even
        // after the appliance list changes.
        [Display(Name = "Installed Array (Wp)")]
        public double InstalledArrayWp { get; set; }

        [Display(Name = "Installed Battery (Wh)")]
        public double InstalledBatteryWh { get; set; }

        [Display(Name = "Largest Motor (W)")]
        public double LargestMotorW { get; set; }

        [Display(Name = "Essential Load (W)")]
        public double EssentialLoadW { get; set; }

        [Display(Name = "Backup Hours")]
        public double BackupHours { get; set; }

        [Display(Name = "Depth of Discharge")]
        public double DepthOfDischarge { get; set; }

        // Sizing warnings (one per line), e.g. no inverter in the catalog is large enough.
        [StringLength(2000)]
        public string? Warnings { get; set; }

        [Display(Name = "Computed")]
        public DateTime ComputedAt { get; set; }

        // JSON copy of every SystemParameter value used, shown on every result page.
        public string ParametersSnapshot { get; set; } = string.Empty;

        public ICollection<FinancialProjection> Projections { get; set; } = new List<FinancialProjection>();
    }
}
