using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SolarFit.Models
{
    // Gives one installer read access to one owner's assessment.
    [Index(nameof(AssessmentId), nameof(InstallerId), IsUnique = true)]
    public class AssessmentShare
    {
        public int Id { get; set; }

        public int AssessmentId { get; set; }
        public Assessment? Assessment { get; set; }

        [Required]
        [StringLength(450)]
        public string InstallerId { get; set; } = string.Empty;
        public ApplicationUser? Installer { get; set; }

        [Display(Name = "Shared")]
        public DateTime SharedAt { get; set; }
    }
}
