using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SolarFit.Models;

namespace SolarFit.Data
{
    // The EF Core gateway to the database. Inheriting IdentityDbContext<ApplicationUser>
    // brings in the AspNetUsers/AspNetRoles/... tables; SolarFit's own DbSets are added in Phase 2.
    public class SolarFitContext : IdentityDbContext<ApplicationUser>
    {
        public SolarFitContext(DbContextOptions<SolarFitContext> options)
            : base(options)
        {
        }
    }
}
