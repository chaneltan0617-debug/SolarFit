using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using SolarFit.Models;

namespace SolarFit.ViewModels
{
    // The Create/Edit form. Only the fields the owner may type are here; UserId, CreatedAt,
    // and Status are set by the controller.
    public class AssessmentFormViewModel : IValidatableObject
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Assessment Name")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Configuration")]
        public ConfigurationType ConfigurationType { get; set; }

        [Range(0, 72, ErrorMessage = "Backup hours must be between 0 and 72.")]
        [Display(Name = "Backup Hours")]
        public double BackupHours { get; set; }

        [Required(ErrorMessage = "Choose your electric utility.")]
        [Display(Name = "Electric Utility")]
        public string UtilityName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a panel model.")]
        [Display(Name = "Panel Model")]
        public int? SelectedPanelId { get; set; }

        [Display(Name = "Battery Model")]
        public int? SelectedBatteryId { get; set; }

        // Dropdown choices, filled by the controller (not posted back by the form).
        [ValidateNever]
        public List<SelectListItem> UtilityOptions { get; set; } = new();

        [ValidateNever]
        public List<SelectListItem> PanelOptions { get; set; } = new();

        [ValidateNever]
        public List<SelectListItem> BatteryOptions { get; set; } = new();

        // Rule that involves two fields, so it can't be a single attribute.
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ConfigurationType != ConfigurationType.GridTied && SelectedBatteryId == null)
            {
                yield return new ValidationResult(
                    "Choose a battery model for off-grid and hybrid systems.",
                    new[] { nameof(SelectedBatteryId) });
            }
        }
    }
}
