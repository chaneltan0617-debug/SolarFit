using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SolarFit.Models
{
    // An installer's offer for a shared assessment. It records the system size as well as
    // the price, so the owner can compare it directly with SolarFit's recommendation.
    public class Quotation
    {
        public int Id { get; set; }

        public int AssessmentId { get; set; }
        public Assessment? Assessment { get; set; }

        [Required]
        [StringLength(450)]
        public string InstallerId { get; set; } = string.Empty;
        public ApplicationUser? Installer { get; set; }

        [Display(Name = "Configuration")]
        public ConfigurationType ConfigurationType { get; set; }

        [Range(0.01, double.MaxValue)]
        [Display(Name = "Array Size (kWp)")]
        public double ArrayKwp { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Battery Capacity (kWh)")]
        public double? BatteryKwh { get; set; }

        [Range(0.01, double.MaxValue)]
        [Display(Name = "Inverter Rating (kW)")]
        public double InverterKw { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        [Display(Name = "Total Price")]
        public decimal TotalPrice { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Valid Until")]
        public DateTime? ValidUntil { get; set; }

        [StringLength(1000)]
        public string? Notes { get; set; }

        // Stored file name of the installer's own PDF quote, if one was uploaded.
        [StringLength(260)]
        [Display(Name = "Attachment")]
        public string? AttachmentPath { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
