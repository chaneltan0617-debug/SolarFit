using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SolarFit.Models;
using SolarFit.ViewModels;

namespace SolarFit.Controllers
{
    // Phase 1 stub so navigation and role protection can be tested. Phase 3 replaces the body
    // with Index (with search)/Create/Edit/Delete/Details.
    [Authorize(Roles = $"{AppRoles.Owner},{AppRoles.Installer}")]
    [Route("assessments")]
    public class AssessmentController : Controller
    {
        [HttpGet("")]
        public IActionResult Index()
        {
            return View("Planned", new PlannedFeatureViewModel
            {
                Title = "Assessments",
                Phase = 3,
                Description = "Create assessments, encode appliances, and view assessments shared with you."
            });
        }
    }
}
