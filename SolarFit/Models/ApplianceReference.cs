using System.ComponentModel.DataAnnotations;

namespace SolarFit.Models
{
    // Typical appliance wattages offered to owners when they encode their load profile.
    public class ApplianceReference
    {
        public int Id { get; set; }

        [Required]
        [StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [Range(0.1, double.MaxValue, ErrorMessage = "Typical watts must be greater than 0.")]
        [Display(Name = "Typical Watts")]
        public double TypicalWatts { get; set; }

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = string.Empty;

        // Default copied into the owner's entry, which they can change.
        [Display(Name = "Motor Load")]
        public bool IsMotorLoad { get; set; }
    }
}
