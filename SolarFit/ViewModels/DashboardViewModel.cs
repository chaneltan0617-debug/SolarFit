namespace SolarFit.ViewModels
{
    // The signed-in home page. Owners and installers see their assessments; administrators
    // see counts for the data they maintain.
    public class DashboardViewModel
    {
        public string Role { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;

        // Owner and installer
        public int TotalCount { get; set; }
        public int SizedCount { get; set; }
        public int NeedsUpdateCount { get; set; }
        public int DraftCount { get; set; }

        // The most recently changed assessment that still has a step to do.
        public AssessmentCardViewModel? ContinueWith { get; set; }
        public List<AssessmentCardViewModel> Recent { get; set; } = new();

        // Administrator
        public int UserCount { get; set; }
        public int OwnerCount { get; set; }
        public int InstallerCount { get; set; }
        public int ActiveComponentCount { get; set; }
        public int RateCount { get; set; }
        public int ParameterCount { get; set; }
        public int AssessmentCount { get; set; }
    }
}
