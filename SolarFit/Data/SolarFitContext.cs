using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SolarFit.Models;

namespace SolarFit.Data
{
    // The EF Core gateway to the database. Inheriting IdentityDbContext<ApplicationUser>
    // brings in the AspNetUsers/AspNetRoles/... tables; the DbSets below are SolarFit's own.
    public class SolarFitContext : IdentityDbContext<ApplicationUser>
    {
        public SolarFitContext(DbContextOptions<SolarFitContext> options)
            : base(options)
        {
        }

        public DbSet<Assessment> Assessments => Set<Assessment>();
        public DbSet<ApplianceEntry> ApplianceEntries => Set<ApplianceEntry>();
        public DbSet<ApplianceReference> ApplianceReferences => Set<ApplianceReference>();
        public DbSet<BillRecord> BillRecords => Set<BillRecord>();
        public DbSet<SizingResult> SizingResults => Set<SizingResult>();
        public DbSet<FinancialProjection> FinancialProjections => Set<FinancialProjection>();
        public DbSet<Component> Components => Set<Component>();
        public DbSet<PriceHistory> PriceHistory => Set<PriceHistory>();
        public DbSet<ElectricityRate> ElectricityRates => Set<ElectricityRate>();
        public DbSet<SystemParameter> SystemParameters => Set<SystemParameter>();
        public DbSet<AssessmentShare> AssessmentShares => Set<AssessmentShare>();
        public DbSet<Quotation> Quotations => Set<Quotation>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        // Store every enum as its name ("GridTied") rather than a number, so the tables are readable.
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<ConfigurationType>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<UsagePeriod>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<AssessmentStatus>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<ComponentType>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<BatteryChemistry>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<BrownoutFrequency>().HaveConversion<string>().HaveMaxLength(20);
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity's own table configuration must run first.
            base.OnModelCreating(builder);

            // Deleting an owner's account deletes their assessments, and through them the
            // appliances, bills, results, projections, shares, and quotations (RA 10173).
            builder.Entity<Assessment>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // A component that is in use can't be deleted; the administrator deactivates it instead.
            builder.Entity<Assessment>()
                .HasOne(a => a.SelectedPanel)
                .WithMany()
                .HasForeignKey(a => a.SelectedPanelId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Assessment>()
                .HasOne(a => a.SelectedBattery)
                .WithMany()
                .HasForeignKey(a => a.SelectedBatteryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SizingResult>()
                .HasOne(r => r.PanelComponent)
                .WithMany()
                .HasForeignKey(r => r.PanelComponentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SizingResult>()
                .HasOne(r => r.BatteryComponent)
                .WithMany()
                .HasForeignKey(r => r.BatteryComponentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SizingResult>()
                .HasOne(r => r.InverterComponent)
                .WithMany()
                .HasForeignKey(r => r.InverterComponentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Shares and quotations already cascade from Assessment. SQL Server rejects a second
            // cascade path from AspNetUsers, so the installer link is NoAction and the cleanup is
            // done in SaveChangesAsync below.
            builder.Entity<AssessmentShare>()
                .HasOne(s => s.Installer)
                .WithMany()
                .HasForeignKey(s => s.InstallerId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Quotation>()
                .HasOne(q => q.Installer)
                .WithMany()
                .HasForeignKey(q => q.InstallerId)
                .OnDelete(DeleteBehavior.NoAction);
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await RemoveLinksToDeletedInstallersAsync(cancellationToken);
            return await base.SaveChangesAsync(cancellationToken);
        }

        // When an account is being deleted, remove the shares and quotations that point to it
        // as the installer, so the delete doesn't fail on the NoAction foreign keys.
        private async Task RemoveLinksToDeletedInstallersAsync(CancellationToken cancellationToken)
        {
            var deletedUserIds = ChangeTracker.Entries<ApplicationUser>()
                .Where(e => e.State == EntityState.Deleted)
                .Select(e => e.Entity.Id)
                .ToList();

            if (deletedUserIds.Count == 0)
            {
                return;
            }

            AssessmentShares.RemoveRange(
                await AssessmentShares.Where(s => deletedUserIds.Contains(s.InstallerId)).ToListAsync(cancellationToken));
            Quotations.RemoveRange(
                await Quotations.Where(q => deletedUserIds.Contains(q.InstallerId)).ToListAsync(cancellationToken));
        }
    }
}
