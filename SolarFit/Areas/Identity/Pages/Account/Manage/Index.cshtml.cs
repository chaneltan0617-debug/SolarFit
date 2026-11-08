// Scaffolded from ASP.NET Core Identity (MIT licence, .NET Foundation) and customized for SolarFit:
// the profile form edits FullName, Location, and a Philippine mobile number.

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SolarFit.Models;

namespace SolarFit.Areas.Identity.Pages.Account.Manage
{
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public IndexModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public string Username { get; set; } = string.Empty;

        [TempData]
        public string? StatusMessage { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required]
            [StringLength(100)]
            [Display(Name = "Full name")]
            public string FullName { get; set; } = string.Empty;

            [StringLength(150)]
            [Display(Name = "Location (city / province)")]
            public string? Location { get; set; }

            // Optional; if given, must be a PH mobile number: 09XXXXXXXXX or +639XXXXXXXXX.
            [RegularExpression(@"^(09|\+639)\d{9}$",
                ErrorMessage = "Enter a Philippine mobile number, e.g. 09171234567 or +639171234567.")]
            [Display(Name = "Mobile number")]
            public string? PhoneNumber { get; set; }
        }

        private void Load(ApplicationUser user)
        {
            Username = user.UserName ?? string.Empty;
            Input = new InputModel
            {
                FullName = user.FullName,
                Location = user.Location,
                PhoneNumber = user.PhoneNumber
            };
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            Load(user);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                Username = user.UserName ?? string.Empty;
                return Page();
            }

            user.FullName = Input.FullName.Trim();
            user.Location = string.IsNullOrWhiteSpace(Input.Location) ? null : Input.Location.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(Input.PhoneNumber) ? null : Input.PhoneNumber.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                StatusMessage = "Error: your profile could not be updated.";
                return RedirectToPage();
            }

            await _signInManager.RefreshSignInAsync(user);
            StatusMessage = "Your profile has been updated.";
            return RedirectToPage();
        }
    }
}
