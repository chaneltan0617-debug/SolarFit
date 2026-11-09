using System.ComponentModel.DataAnnotations;

namespace SolarFit.Models
{
    // The fixed choice lists used by the data model. [Display] supplies the text shown in
    // dropdowns; the database stores the member name as text (see SolarFitContext).

    public enum ConfigurationType
    {
        [Display(Name = "Grid-tied")]
        GridTied,

        [Display(Name = "Off-grid")]
        OffGrid,

        [Display(Name = "Hybrid")]
        Hybrid
    }

    // Worded for owners: when the appliance is mostly switched on.
    public enum UsagePeriod
    {
        [Display(Name = "Mostly daytime")]
        Daytime,

        [Display(Name = "Mostly at night")]
        Nighttime,

        [Display(Name = "Day and night")]
        Continuous
    }

    // The owner's answer to "How often do brownouts affect you?". Converted to backup hours
    // with the BackupHoursSometimes / BackupHoursOften parameters, never a number in code.
    public enum BrownoutFrequency
    {
        [Display(Name = "Rarely")]
        Rarely,

        [Display(Name = "Sometimes - a few hours")]
        Sometimes,

        [Display(Name = "Often - half a day or longer")]
        Often
    }

    public enum AssessmentStatus
    {
        [Display(Name = "Draft")]
        Draft,

        [Display(Name = "Computed")]
        Computed,

        // Appliances or settings changed after the last computation.
        [Display(Name = "Needs recompute")]
        Outdated
    }

    public enum ComponentType
    {
        Panel,
        Battery,
        Inverter
    }

    public enum BatteryChemistry
    {
        [Display(Name = "Lead-acid")]
        LeadAcid,

        [Display(Name = "LiFePO4")]
        LiFePO4
    }
}
