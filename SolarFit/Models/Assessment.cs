using System.ComponentModel.DataAnnotations;

namespace SolarFit.Models
{
    // One owner's solar sizing case: the load profile (appliances), the configuration
    // being sized, and the components chosen from the catalog.
    public class Assessment
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Assessment Name")]
        public string Name { get; set; } = string.Empty;

        // Set by the application when the assessment is created, never typed by the user.
        [Display(Name = "Created")]
        public DateTime CreatedAt { get; set; }

        [Display(Name = "Configuration")]
        public ConfigurationType ConfigurationType { get; set; }

        // Hours of battery backup wanted for critical loads during an outage (Hybrid).
        [Range(0, 72)]
        [Display(Name = "Backup Hours")]
        public double BackupHours { get; set; }

        public AssessmentStatus Status { get; set; } = AssessmentStatus.Draft;

        // Matches ElectricityRate.UtilityName; the latest rate for this utility is used.
        [Required]
        [StringLength(100)]
        [Display(Name = "Electric Utility")]
        public string UtilityName { get; set; } = string.Empty;

        [Display(Name = "Panel Model")]
        public int? SelectedPanelId { get; set; }
        public Component? SelectedPanel { get; set; }

        // Not used for grid-tied systems.
        [Display(Name = "Battery Model")]
        public int? SelectedBatteryId { get; set; }
        public Component? SelectedBattery { get; set; }

        public ICollection<ApplianceEntry> Appliances { get; set; } = new List<ApplianceEntry>();
        public ICollection<BillRecord> BillRecords { get; set; } = new List<BillRecord>();
        public ICollection<SizingResult> SizingResults { get; set; } = new List<SizingResult>();
        public ICollection<AssessmentShare> Shares { get; set; } = new List<AssessmentShare>();
        public ICollection<Quotation> Quotations { get; set; } = new List<Quotation>();
    }
}
