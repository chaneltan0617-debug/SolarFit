using System.ComponentModel.DataAnnotations;

namespace SolarFit.Models
{
    // One line of an owner's load profile, e.g. "Ceiling fan, 75 W, x3, 8 h/day, Nighttime".
    public class ApplianceEntry
    {
        public int Id { get; set; }

        public int AssessmentId { get; set; }
        public Assessment? Assessment { get; set; }

        [Required]
        [StringLength(80)]
        [Display(Name = "Appliance")]
        public string Name { get; set; } = string.Empty;

        // Watts and HoursPerDay are nullable on purpose: an entry may be saved incomplete,
        // but the assessment cannot be computed while any entry is missing either value.
        [Range(0.1, double.MaxValue, ErrorMessage = "Watts must be greater than 0.")]
        public double? Watts { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
        public int Quantity { get; set; } = 1;

        [Range(0, 24, ErrorMessage = "Hours per day must be between 0 and 24.")]
        [Display(Name = "Hours per Day")]
        public double? HoursPerDay { get; set; }

        [Display(Name = "Usage Period")]
        public UsagePeriod UsagePeriod { get; set; }

        [Display(Name = "Critical Load")]
        public bool IsCritical { get; set; }

        // Motors (aircon, refrigerator, pump) draw a starting surge the inverter must handle.
        [Display(Name = "Motor Load")]
        public bool IsMotorLoad { get; set; }
    }
}
