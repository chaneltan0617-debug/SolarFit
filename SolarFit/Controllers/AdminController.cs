using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SolarFit.Models;
using SolarFit.ViewModels;

namespace SolarFit.Controllers
{
    // Administrator-only area. The class-level [Authorize] applies to every action, so a
    // non-administrator who types an /admin URL directly is refused by the server.
    [Authorize(Roles = AppRoles.Administrator)]
    [Route("admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [HttpGet("")]
        public IActionResult Index()
        {
            return RedirectToAction(nameof(Users));
        }

        [HttpGet("users")]
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.OrderBy(u => u.Email).ToListAsync();

            var rows = new List<AdminUserViewModel>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                rows.Add(new AdminUserViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.FullName,
                    Location = user.Location,
                    EmailConfirmed = user.EmailConfirmed,
                    Role = roles.FirstOrDefault() ?? "(none)"
                });
            }

            return View(rows);
        }

        // Switches an account between Owner and Installer. Each user holds exactly one of the two.
        [HttpPost("users/{id}/role")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetRole(string id, string role)
        {
            if (role != AppRoles.Owner && role != AppRoles.Installer)
            {
                return BadRequest();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (await _userManager.IsInRoleAsync(user, AppRoles.Administrator))
            {
                TempData["AdminStatus"] = "Administrator accounts cannot be changed here.";
                return RedirectToAction(nameof(Users));
            }

            var current = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, current.Where(r => r == AppRoles.Owner || r == AppRoles.Installer));
            await _userManager.AddToRoleAsync(user, role);

            // Changing the security stamp invalidates the user's existing sign-in cookie (checked
            // every minute, see Program.cs), so the old role stops working instead of lingering.
            await _userManager.UpdateSecurityStampAsync(user);

            TempData["AdminStatus"] = $"{user.Email} is now an {role}.";
            return RedirectToAction(nameof(Users));
        }

        [HttpGet("components")]
        public IActionResult Components()
        {
            return Planned("Component catalog", "Panels, batteries, and inverters with prices and expected life.");
        }

        [HttpGet("rates")]
        public IActionResult Rates()
        {
            return Planned("Electricity rates", "Retail and export-credit rates per utility.");
        }

        [HttpGet("parameters")]
        public IActionResult Parameters()
        {
            return Planned("Engineering parameters", "Peak sun hours, performance ratio, depth of discharge, and the other sizing parameters.");
        }

        [HttpGet("appliances")]
        public IActionResult Appliances()
        {
            return Planned("Appliance reference list", "Typical wattages offered when owners encode appliances.");
        }

        private ViewResult Planned(string title, string description)
        {
            return View("Planned", new PlannedFeatureViewModel { Title = title, Phase = 7, Description = description });
        }
    }
}
