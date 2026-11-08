// Scaffolded from ASP.NET Core Identity (MIT licence, .NET Foundation) and customized for SolarFit:
// the "click here to confirm" shortcut is removed because a real email sender is registered, the
// email arrives through TempData instead of the URL, and the page no longer reveals whether an
// email address has an account.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SolarFit.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterConfirmationModel : PageModel
    {
        public const string EmailKey = "RegisteredEmail";

        private readonly IWebHostEnvironment _env;

        public RegisterConfirmationModel(IWebHostEnvironment env)
        {
            _env = env;
        }

        public string Email { get; set; } = string.Empty;

        public bool IsDevelopment => _env.IsDevelopment();

        public IActionResult OnGet()
        {
            if (TempData[EmailKey] is not string email)
            {
                return LocalRedirect(Url.Content("~/"));
            }

            Email = email;
            return Page();
        }
    }
}
