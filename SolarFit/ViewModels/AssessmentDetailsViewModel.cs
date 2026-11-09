using System.ComponentModel.DataAnnotations;
using SolarFit.Models;

namespace SolarFit.ViewModels
{
    // The Details page: assessment summary, appliance table, and (for the owner) the
    // appliance editor and sharing controls.
    public class AssessmentDetailsViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ConfigurationType ConfigurationType { get; set; }
        public AssessmentStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string UtilityName { get; set; } = string.Empty;
        public string PanelLabel { get; set; } = string.Empty;
        public string? BatteryLabel { get; set; }
        public double BackupHours { get; set; }
        public string OwnerName { get; set; } = string.Empty;

        // True for the owner; false for an installer viewing a shared assessment.
        public bool IsOwner { get; set; }

        public List<ApplianceRowViewModel> Appliances { get; set; } = new();
        public ApplianceFormViewModel NewAppliance { get; set; } = new();
        public List<ApplianceReferenceOption> References { get; set; } = new();
        public List<ShareRowViewModel> Shares { get; set; } = new();
        public ShareFormViewModel ShareForm { get; set; } = new();
    }

    public class ShareRowViewModel
    {
        public int ShareId { get; set; }
        public string InstallerName { get; set; } = string.Empty;
        public string InstallerEmail { get; set; } = string.Empty;
        public DateTime SharedAt { get; set; }
    }

    public class ShareFormViewModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Installer's email")]
        public string InstallerEmail { get; set; } = string.Empty;
    }

    // The Delete confirmation page.
    public class AssessmentDeleteViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ConfigurationType ConfigurationType { get; set; }
        public AssessmentStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ApplianceCount { get; set; }
        public int ShareCount { get; set; }
    }
}
