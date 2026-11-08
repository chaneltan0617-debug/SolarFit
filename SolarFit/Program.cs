using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;
using SolarFit.Services;

var builder = WebApplication.CreateBuilder(args);

// ---- Services (dependency injection registrations) ----

var connectionString = builder.Configuration.GetConnectionString("SolarFitConnection")
    ?? throw new InvalidOperationException("Connection string 'SolarFitConnection' not found.");
builder.Services.AddDbContext<SolarFitContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity: password hashing, sign-in cookies, email confirmation, and role support.
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        // Off for now so accounts can log in straight after registering; switched on in
        // Phase 8 once a real SMTP sender delivers the confirmation emails.
        options.SignIn.RequireConfirmedAccount = builder.Configuration.GetValue<bool>("Identity:RequireConfirmedAccount");
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<SolarFitContext>();

// Re-check each sign-in cookie against the database every minute (default is 30), so an
// administrator's role change or a password reset takes effect promptly.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.AddTransient<IEmailSender, DevFolderEmailSender>();

builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddControllersWithViews();

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services, applyMigrations: app.Environment.IsDevelopment());

// ---- HTTP request pipeline (order matters) ----

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// MVC controllers use attribute routing only ([Route]/[HttpGet] on each controller and action).
app.MapControllers()
   .WithStaticAssets();

// Identity's Register/Login/Manage pages are Razor Pages under Areas/Identity.
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
