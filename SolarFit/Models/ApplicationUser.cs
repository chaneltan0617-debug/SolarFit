using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SolarFit.Models
{
    // The account record. IdentityUser already supplies Id, Email, UserName,
    // PasswordHash, etc.; SolarFit adds the two profile fields from the data model.
    public class ApplicationUser : IdentityUser
    {
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(150)]
        public string? Location { get; set; }
    }
}
