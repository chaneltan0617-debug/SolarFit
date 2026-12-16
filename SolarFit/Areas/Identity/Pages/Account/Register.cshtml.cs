// Scaffolded from ASP.NET Core Identity (MIT licence, .NET Foundation) and customized for SolarFit:
// collects FullName and Location, assigns every new account the Owner role, and drops external logins.

using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;

namespace SolarFit.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly SolarFitContext _context;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            SolarFitContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required]
            [StringLength(100)]
            [Display(Name = "Full name")]
            public string FullName { get; set; } = string.Empty;

            [StringLength(150)]
            [Display(Name = "Location (city / province)")]
            public string? Location { get; set; }

            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; } = string.Empty;

            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public IActionResult OnGet(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return LocalRedirect(Url.Content("~/"));
            }

            ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return LocalRedirect(Url.Content("~/"));
            }

            returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Content("~/");
            ReturnUrl = returnUrl;
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = new ApplicationUser
            {
                UserName = Input.Email,
                Email = Input.Email,
                FullName = Input.FullName.Trim(),
                Location = string.IsNullOrWhiteSpace(Input.Location) ? null : Input.Location.Trim()
            };

            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                var result = await _userManager.CreateAsync(user, Input.Password);
                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return Page();
                }

                result = await _userManager.AddToRoleAsync(user, AppRoles.Owner);
                if (!result.Succeeded)
                {
                    _logger.LogWarning("Owner role assignment failed during registration: {Errors}", string.Join(", ", result.Errors.Select(e => e.Code)));
                    ModelState.AddModelError(string.Empty, "SolarFit couldn't set up your account. Please try again.");
                    return Page();
                }
                await transaction.CommitAsync();
            }
            catch (Exception ex) when (ex is System.Data.Common.DbException or DbUpdateException)
            {
                _logger.LogError(ex, "Could not save the new SolarFit account.");
                ModelState.AddModelError(string.Empty, "SolarFit couldn't save your account. Please try again.");
                return Page();
            }

            _logger.LogInformation("User {UserId} registered as {Role}.", user.Id, AppRoles.Owner);

            var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
            var callbackUrl = Url.Page(
                "/Account/ConfirmEmail",
                pageHandler: null,
                values: new { area = "Identity", userId = user.Id, code, returnUrl },
                protocol: Request.Scheme)!;

            try
            {
                await _emailSender.SendEmailAsync(Input.Email, "Confirm your SolarFit account",
                    $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Net.Mail.SmtpException or OperationCanceledException)
            {
                _logger.LogError(ex, "Could not deliver the confirmation message for user {UserId}.", user.Id);
                if (_userManager.Options.SignIn.RequireConfirmedAccount)
                {
                    TempData[RegisterConfirmationModel.EmailKey] = Input.Email;
                    TempData["ConfirmationDeliveryFailed"] = true;
                    return RedirectToPage("RegisterConfirmation");
                }
            }

            if (_userManager.Options.SignIn.RequireConfirmedAccount)
            {
                // Passed via TempData rather than the query string so the email address
                // doesn't end up in browser history or server logs.
                TempData[RegisterConfirmationModel.EmailKey] = Input.Email;
                return RedirectToPage("RegisterConfirmation");
            }

            // Confirmation not required (Identity:RequireConfirmedAccount = false): log in now.
            await _signInManager.SignInAsync(user, isPersistent: false);
            return LocalRedirect(returnUrl);
        }
    }
}
