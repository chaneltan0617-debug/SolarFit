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

    // One assessment in a list (the table, the phone cards, and the dashboard).
    public class AssessmentCardViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool HasGridConnection { get; set; }
        public string? UtilityName { get; set; }
        public ConfigurationType? ChosenSetup { get; set; }
        public AssessmentStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int ApplianceCount { get; set; }

        // Shown to installers so they know whose assessment it is.
        public string? OwnerName { get; set; }

        // A draft has never been sized; computed or outdated ones have results.
        public bool HasResults => Status != AssessmentStatus.Draft;

        public string ElectricityLabel => HasGridConnection ? UtilityName ?? string.Empty : "No electricity connection";

        // What the owner should do next, in the words used by the step tracker.
        public (int Step, string Label, bool GoesToCompare) NextStep =>
            ApplianceCount == 0 ? (JourneyStepsViewModel.Appliances, "List your appliances", false)
            : Status == AssessmentStatus.Draft ? (JourneyStepsViewModel.Sizing, "Size the system", false)
            : Status == AssessmentStatus.Outdated ? (JourneyStepsViewModel.Sizing, "Size again: details changed", false)
            : ChosenSetup == null ? (JourneyStepsViewModel.Compare, "Compare and choose a setup", true)
            : (JourneyStepsViewModel.Compare, "Review your chosen setup", true);

        public bool IsComplete => Status == AssessmentStatus.Computed && ChosenSetup != null;
    }
}
