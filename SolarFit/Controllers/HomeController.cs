using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SolarFit.ViewModels;

namespace SolarFit.Controllers
{
    // Public pages: landing page, about page, and the error page used in production.
    public class HomeController : Controller
    {
        [HttpGet("")]
        public IActionResult Index()
        {
            return View();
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
