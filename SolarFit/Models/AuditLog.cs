using System.ComponentModel.DataAnnotations;

namespace SolarFit.Models
{
    // A record of an administrative change (e.g. a parameter or price update).
    // UserId is kept as plain text, not a foreign key, so the log survives account deletion.
    public class AuditLog
    {
        public int Id { get; set; }

        [StringLength(450)]
        public string? UserId { get; set; }

        [Required]
        [StringLength(50)]
        public string Action { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Display(Name = "Entity")]
        public string EntityName { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Entity ID")]
        public string? EntityId { get; set; }

        // What changed, e.g. "PeakSunHours: 4.5 -> 4.8".
        [StringLength(1000)]
        public string? Details { get; set; }

        public DateTime Timestamp { get; set; }
    }
}
