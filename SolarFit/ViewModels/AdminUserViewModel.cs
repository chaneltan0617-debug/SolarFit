using SolarFit.Models;

namespace SolarFit.ViewModels
{
    // One row of the Admin > Users table.
    public class AdminUserViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Location { get; set; }
        public bool EmailConfirmed { get; set; }
        public string Role { get; set; } = string.Empty;

        public bool IsAdministrator => Role == AppRoles.Administrator;
    }
}
