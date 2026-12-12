using System.Net;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace SolarFit.Services
{
    // Development stand-in for a real mail server. Identity calls SendEmailAsync for
    // confirmation and password-reset messages; instead of sending, each message is
    // saved as an .html file so its link can be opened in a browser.
    // Used when an SMTP provider has not been configured.
    public class DevFolderEmailSender : IEmailSender
    {
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;
        private readonly ILogger<DevFolderEmailSender> _logger;

        public DevFolderEmailSender(IWebHostEnvironment env, IConfiguration config, ILogger<DevFolderEmailSender> logger)
        {
            _env = env;
            _config = config;
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var folder = Path.Combine(_env.ContentRootPath, _config["DevEmail:Folder"] ?? "App_Data/dev-emails");
            Directory.CreateDirectory(folder);

            var invalid = Path.GetInvalidFileNameChars();
            var safeRecipient = new string(email.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
            var path = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}_{safeRecipient}.html");

            var document =
                $"""
                <!doctype html>
                <html><head><meta charset="utf-8"><title>{WebUtility.HtmlEncode(subject)}</title></head>
                <body style="font-family:sans-serif">
                <p><strong>To:</strong> {WebUtility.HtmlEncode(email)}<br><strong>Subject:</strong> {WebUtility.HtmlEncode(subject)}</p>
                <hr>
                {htmlMessage}
                </body></html>
                """;

            await File.WriteAllTextAsync(path, document);
            _logger.LogInformation("Development email to {Email} saved to {Path}", email, path);
        }
    }
}
