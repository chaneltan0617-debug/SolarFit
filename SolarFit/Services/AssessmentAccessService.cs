using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;

namespace SolarFit.Services
{
    // Answers "may this user see / change this assessment?" in one place, so the
    // Assessment and Appliance controllers apply exactly the same rule.
    // Owners may change their own assessments; installers may only view shared ones.
    public class AssessmentAccessService
    {
        private readonly SolarFitContext _context;

        public AssessmentAccessService(SolarFitContext context)
        {
            _context = context;
        }

        // The assessment if userId owns it, otherwise null (the caller returns NotFound).
        public async Task<Assessment?> FindOwnedAsync(int assessmentId, string userId)
        {
            return await _context.Assessments
                .FirstOrDefaultAsync(a => a.Id == assessmentId && a.UserId == userId);
        }

        // True if userId owns the assessment or it has been shared with them.
        public async Task<bool> CanViewAsync(int assessmentId, string userId)
        {
            return await _context.Assessments.AnyAsync(a => a.Id == assessmentId &&
                (a.UserId == userId || a.Shares.Any(s => s.InstallerId == userId)));
        }

        // A computed assessment whose inputs change must be computed again.
        public void MarkOutdated(Assessment assessment)
        {
            if (assessment.Status == AssessmentStatus.Computed)
            {
                assessment.Status = AssessmentStatus.Outdated;
            }
        }
    }
}
