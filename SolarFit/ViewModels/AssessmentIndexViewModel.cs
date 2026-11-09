using SolarFit.Models;

namespace SolarFit.ViewModels
{
    // The Assessments list page: "My assessments" for owners, "Shared with me" for installers.
    public class AssessmentIndexViewModel
    {
        public string? Search { get; set; }
        public bool IsInstallerView { get; set; }
        public List<AssessmentCardViewModel> Assessments { get; set; } = new();
    }

    // One card on the list page (rendered by the _AssessmentCard partial view).
    public class AssessmentCardViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool HasGridConnection { get; set; }
        public string? UtilityName { get; set; }
        public ConfigurationType? ChosenSetup { get; set; }
        public AssessmentStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ApplianceCount { get; set; }

        // Shown to installers so they know whose assessment it is.
        public string? OwnerName { get; set; }
    }
}
