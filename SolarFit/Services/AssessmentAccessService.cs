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

        // The assessments a user may list: their own (owner) or those shared with them (installer).
        public IQueryable<Assessment> ListFor(string userId, bool isInstaller)
        {
            return isInstaller
                ? _context.Assessments.Where(a => a.Shares.Any(s => s.InstallerId == userId))
                : _context.Assessments.Where(a => a.UserId == userId);
        }

        // True if userId owns the assessment or it has been shared with them.
        public async Task<bool> CanViewAsync(int assessmentId, string userId)
        {
            return await _context.Assessments.AnyAsync(a => a.Id == assessmentId &&
                (a.UserId == userId || a.Shares.Any(s => s.InstallerId == userId)));
        }

        // Called when an input of the sizing changes (an appliance, the provider, brownouts):
        // records the time, and a computed assessment must then be computed again.
        public void RecordInputChange(Assessment assessment)
        {
            assessment.UpdatedAt = DateTime.Now;
            if (assessment.Status == AssessmentStatus.Computed)
            {
                assessment.Status = AssessmentStatus.Outdated;
            }
        }
    }
}
