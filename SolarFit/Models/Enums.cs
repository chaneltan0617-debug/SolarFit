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

    public enum UsagePeriod
    {
        [Display(Name = "Daytime")]
        Daytime,

        [Display(Name = "Nighttime")]
        Nighttime,

        [Display(Name = "Continuous")]
        Continuous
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
