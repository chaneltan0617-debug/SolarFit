namespace SolarFit.Models
{
    // Role names in one place so [Authorize(Roles = ...)] and the seeder can't drift apart.
    public static class AppRoles
    {
        public const string Owner = "Owner";
        public const string Installer = "Installer";
        public const string Administrator = "Administrator";

        public static readonly string[] All = [Owner, Installer, Administrator];
    }
}
