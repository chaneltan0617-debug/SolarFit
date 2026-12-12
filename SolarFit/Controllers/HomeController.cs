using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;
using SolarFit.Services;
using SolarFit.ViewModels;

namespace SolarFit.Controllers
{
    // The home page (a landing page for visitors, a dashboard once signed in), the about page,
    // and the error page used in production.
    public class HomeController : Controller
    {
        // How many assessments the dashboard lists under "Recent". A display choice, not an engineering value.
        private const int RecentCount = 5;

        private readonly SolarFitContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AssessmentAccessService _access;
        private readonly SamplePreviewService _samplePreview;

        public HomeController(
            SolarFitContext context,
            UserManager<ApplicationUser> userManager,
            AssessmentAccessService access,
            SamplePreviewService samplePreview)
        {
            _context = context;
            _userManager = userManager;
            _access = access;
            _samplePreview = samplePreview;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var user = User.Identity?.IsAuthenticated == true ? await _userManager.GetUserAsync(User) : null;
            if (user == null)
            {
                return View(await BuildLandingAsync()); // the public landing page
            }

            var model = new DashboardViewModel
            {
                FirstName = (string.IsNullOrWhiteSpace(user.FullName) ? user.Email ?? string.Empty : user.FullName).Split(' ')[0]
            };

            if (User.IsInRole(AppRoles.Administrator))
            {
                model.Role = AppRoles.Administrator;
                model.UserCount = await _context.Users.CountAsync();
                model.OwnerCount = (await _userManager.GetUsersInRoleAsync(AppRoles.Owner)).Count;
                model.InstallerCount = (await _userManager.GetUsersInRoleAsync(AppRoles.Installer)).Count;
                model.ActiveComponentCount = await _context.Components.CountAsync(c => c.IsActive);
                model.RateCount = await _context.ElectricityRates.CountAsync();
                model.ParameterCount = await _context.SystemParameters.CountAsync();
                model.AssessmentCount = await _context.Assessments.CountAsync();
                return View("Dashboard", model);
            }

            var isInstaller = User.IsInRole(AppRoles.Installer);
            model.Role = isInstaller ? AppRoles.Installer : AppRoles.Owner;

            var all = await _access.ListFor(user.Id, isInstaller)
                .OrderByDescending(a => a.UpdatedAt)
                .Select(AssessmentController.ToCard(isInstaller))
                .ToListAsync();

            model.TotalCount = all.Count;
            model.SizedCount = all.Count(a => a.Status == AssessmentStatus.Computed);
            model.NeedsUpdateCount = all.Count(a => a.Status == AssessmentStatus.Outdated);
            model.DraftCount = all.Count(a => a.Status == AssessmentStatus.Draft);
            model.Recent = all.Take(RecentCount).ToList();
            model.ContinueWith = isInstaller ? null : all.FirstOrDefault(a => !a.IsComplete);

            return View("Dashboard", model);
        }

        // Real numbers for the landing page: counts from the database and a live example sizing.
        private async Task<LandingViewModel> BuildLandingAsync()
        {
            var lifeYears = await _context.SystemParameters
                .Where(p => p.Key == ParameterKeys.SystemLifeYears)
                .Select(p => (decimal?)p.Value)
                .FirstOrDefaultAsync();

            var model = new LandingViewModel
            {
                SetupCount = SizingService.ApplicableConfigurations(true).Count,
                ApplianceChoices = await _context.ApplianceReferences.CountAsync(),
                AssumptionCount = await _context.SystemParameters.CountAsync(),
                ProjectionYears = lifeYears == null ? null : (int)lifeYears.Value
            };

            var sample = await _samplePreview.BuildAsync();
            if (sample != null)
            {
                model.SampleDailyEnergyWh = sample.DailyEnergyWh;
                model.SampleUtility = sample.UtilityName;
                model.SampleRateEffectiveDate = sample.RateEffectiveDate;
                model.SampleSetups = sample.Setups.Select(s => new LandingSetupViewModel
                {
                    Configuration = s.Sizing.Configuration,
                    PanelCount = s.Sizing.PanelCount,
                    BatteryCount = s.Sizing.BatteryCount,
                    TotalCost = s.Finance.TotalCost,
                    PaybackYear = s.Finance.PaybackYear,
                    IsSuggested = s.Sizing.Configuration == sample.Suggested
                }).ToList();
            }

            return model;
        }

        [HttpGet("about")]
        public IActionResult About()
        {
            return View();
        }

        // [Route] rather than [HttpGet] so failed POST requests can also be re-executed here.
        [Route("error")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
