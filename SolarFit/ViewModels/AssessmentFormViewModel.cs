using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using SolarFit.Models;

namespace SolarFit.ViewModels
{
    // The Create/Edit form. It asks only what an owner knows about their place; the setup
    // (grid-tied / off-grid / hybrid) and the components are worked out by SolarFit.
    public class AssessmentFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Give this place a name, e.g. \"Our house\".")]
        [StringLength(100)]
        [Display(Name = "What should we call this place?")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "We have no electricity connection")]
        public bool NoGridConnection { get; set; }

        // The provider and brownout questions only apply to a place with a grid connection.
        [RequiredUnless(nameof(NoGridConnection),
            ErrorMessage = "Choose your electricity provider, or tick \"We have no electricity connection\".")]
        [Display(Name = "Who provides your electricity?")]
        public string? UtilityName { get; set; }

        [RequiredUnless(nameof(NoGridConnection), ErrorMessage = "Tell us how often brownouts affect you.")]
        [Display(Name = "How often do brownouts affect you?")]
        public BrownoutFrequency? BrownoutFrequency { get; set; }

        // Dropdown choices, filled by the controller (not posted back by the form).
        [ValidateNever]
        public List<SelectListItem> UtilityOptions { get; set; } = new();
    }
}
