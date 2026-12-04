using System.ComponentModel.DataAnnotations;

namespace SolarFit.Models
{
    // One owner's solar sizing case. The owner describes the place in everyday terms
    // (electricity provider, brownouts, appliances); SolarFit makes the technical choices.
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

        // Set by the application whenever the assessment or its appliances, bills, or results
        // change; the dashboard uses it for "continue where you left off".
        [Display(Name = "Last Updated")]
        public DateTime UpdatedAt { get; set; }

        // False for a place with no utility connection: only an off-grid system applies.
        [Display(Name = "Grid Connection")]
        public bool HasGridConnection { get; set; } = true;

        // Matches ElectricityRate.UtilityName; null when there is no grid connection.
        [StringLength(100)]
        [Display(Name = "Electricity Provider")]
        public string? UtilityName { get; set; }

        // Null when there is no grid connection (there are no brownouts to back up).
        [Display(Name = "Brownouts")]
        public BrownoutFrequency? BrownoutFrequency { get; set; }

        // Hours the battery should keep essential appliances running in a brownout. Set from the
        // owner's brownout answer and the BackupHours* parameters when the assessment is saved.
        [Display(Name = "Backup Hours")]
        public double BackupHours { get; set; }

        // The setup the owner picks after SolarFit compares grid-tied, off-grid, and hybrid.
        // Null until then; off-grid automatically when there is no grid connection.
        [Display(Name = "Chosen Setup")]
        public ConfigurationType? ConfigurationType { get; set; }

        public AssessmentStatus Status { get; set; } = AssessmentStatus.Draft;

        // Optional overrides from the results page. Null means SolarFit picks the component.
        [Display(Name = "Panel Model")]
        public int? SelectedPanelId { get; set; }
        public Component? SelectedPanel { get; set; }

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
