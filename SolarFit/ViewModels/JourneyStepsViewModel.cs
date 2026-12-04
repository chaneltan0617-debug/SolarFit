namespace SolarFit.ViewModels
{
    // The step tracker shown above the assessment pages:
    // 1 About the place -> 2 Appliances -> 3 Sizing -> 4 Compare.
    public class JourneyStepsViewModel
    {
        public const int Place = 1;
        public const int Appliances = 2;
        public const int Sizing = 3;
        public const int Compare = 4;

        public int Current { get; set; }

        // Null on the New assessment page, before the assessment exists.
        public int? AssessmentId { get; set; }

        // Steps 3 and 4 can only be opened once the system has been sized.
        public bool HasResults { get; set; }
    }
}
