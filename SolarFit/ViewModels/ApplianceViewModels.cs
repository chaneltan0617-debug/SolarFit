using System.ComponentModel.DataAnnotations;
using SolarFit.Models;

namespace SolarFit.ViewModels
{
    // The Add/Edit appliance form, posted by AJAX to ApplianceController.
    public class ApplianceFormViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(80)]
        [Display(Name = "Appliance")]
        public string Name { get; set; } = string.Empty;

        // May be left blank and filled in later; the assessment can't be computed until it is.
        [Range(0.1, double.MaxValue, ErrorMessage = "Power must be more than 0 watts.")]
        [Display(Name = "Power (watts)")]
        public double? Watts { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Enter at least 1.")]
        [Display(Name = "How many")]
        public int Quantity { get; set; } = 1;

        [Range(0, 24, ErrorMessage = "A day has 24 hours; enter 0 to 24.")]
        [Display(Name = "Hours used per day")]
        public double? HoursPerDay { get; set; }

        [Display(Name = "When is it used?")]
        public UsagePeriod UsagePeriod { get; set; }

        [Display(Name = "Essential: keep it running during brownouts")]
        public bool IsCritical { get; set; }

        [Display(Name = "Has a motor or compressor (aircon, refrigerator, pump, washing machine)")]
        public bool IsMotorLoad { get; set; }
    }

    // One row of the appliance table (rendered by the _ApplianceRow partial view).
    public class ApplianceRowViewModel
    {
        public int Id { get; set; }
        public int AssessmentId { get; set; }
        public string Name { get; set; } = string.Empty;
        public double? Watts { get; set; }
        public int Quantity { get; set; }
        public double? HoursPerDay { get; set; }
        public UsagePeriod UsagePeriod { get; set; }
        public bool IsCritical { get; set; }
        public bool IsMotorLoad { get; set; }
        public bool CanEdit { get; set; }

        // Missing a value needed for computation.
        public bool IsIncomplete => Watts == null || HoursPerDay == null;
    }

    // A reference-list entry offered in the "choose from list" box.
    public class ApplianceReferenceOption
    {
        public string Name { get; set; } = string.Empty;
        public double TypicalWatts { get; set; }
        public string Category { get; set; } = string.Empty;
        public bool IsMotorLoad { get; set; }
    }
}
