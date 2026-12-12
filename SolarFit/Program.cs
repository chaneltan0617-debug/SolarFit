using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Localization;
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
        // Enable confirmation after verifying delivery through the configured mail provider.
        options.SignIn.RequireConfirmedAccount = builder.Configuration.GetValue<bool>("Identity:RequireConfirmedAccount");
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<SolarFitContext>();

// Re-check each sign-in cookie against the database every minute (default is 30), so an
// administrator's role change or a password reset takes effect promptly.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

if (string.IsNullOrWhiteSpace(builder.Configuration["Smtp:Host"]))
{
    builder.Services.AddTransient<IEmailSender, DevFolderEmailSender>();
}
else
{
    builder.Services.AddOptions<SmtpOptions>().BindConfiguration("Smtp")
        .Validate(options => System.Net.Mail.MailAddress.TryCreate(options.FromAddress, out _),
            "Smtp:FromAddress must be a valid email address.")
        .Validate(options => options.Port is > 0 and <= 65535, "Smtp:Port must be between 1 and 65535.")
        .Validate(options => string.IsNullOrWhiteSpace(options.Username) == string.IsNullOrWhiteSpace(options.Password),
            "Smtp:Username and Smtp:Password must be configured together.")
        .ValidateOnStart();
    builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
}
builder.Services.AddScoped<AssessmentAccessService>();
builder.Services.AddScoped<ParameterService>();
builder.Services.AddScoped<ISizingService, SizingService>();
builder.Services.AddScoped<IFinancialService, FinancialService>();
builder.Services.AddScoped<SizingRunService>();
builder.Services.AddScoped<SamplePreviewService>();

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

// English (Philippines) for every request: amounts show as ₱7,500 and decimal input uses a
// dot, regardless of the server's Windows region settings.
var philippineCulture = new CultureInfo("en-PH");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(philippineCulture),
    SupportedCultures = new[] { philippineCulture },
    SupportedUICultures = new[] { philippineCulture }
});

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
