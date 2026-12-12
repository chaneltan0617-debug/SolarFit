# SolarFit

SolarFit is an ASP.NET Core web application for preliminary solar PV sizing and financial comparisons. An owner records a place's appliances and grid conditions, then compares grid-tied, hybrid, and off-grid estimates. Owners can share assessments with installers for review and quotations.

SolarFit uses Philippine sample reference values and formats values with the `en-PH` culture. Equipment prices vary by brand, model, and supplier and change over time. Administrators can update the catalog with current supplier quotes. Recalculate an assessment to apply updated prices. Use verified local rates and engineering assumptions when preparing estimates.

## Development status

**Ready for local peer testing.** Use the GitHub repository and the [local demo account setup](#peer-testing-from-the-repo) for the class exercise.

| Area | Status |
| --- | --- |
| Owner workflow | Create assessments, enter appliances and utility bills, compare eligible solar setups, and print a sizing report. |
| Installer workflow | Open shared assessments and submit quotations. Owners can review quotations and revoke installer access. |
| Administration | Manage user roles, catalog availability, equipment price sources, utility rates, and sizing assumptions. |
| Verification | 73 unit tests passed. Local SQL Server checks covered both demo logins, assessment sharing, quotations, reports, and equipment price history. |

**Known gaps.** Saved estimates can still display previous inputs after an assessment changes. Run sizing again before comparing or printing. The payback estimate uses the catalog export-credit rate when available, so verify that assumption for the household. Hosted email confirmation and password reset still need an end-to-end delivery check.

## Requirements

- .NET 10 SDK
- SQL Server. The default development connection uses SQL Server LocalDB, which is available on Windows with the relevant SQL Server components. For another SQL Server instance, override the connection string as described below.

## Run locally

From the repository root in PowerShell:

```powershell
dotnet tool restore
dotnet user-secrets set "SeedAdmin:Password" "Use-A-Strong-Local-Password" --project SolarFit/SolarFit.csproj
dotnet run --project SolarFit/SolarFit.csproj --launch-profile https
```

Open [https://localhost:7157](https://localhost:7157). If the browser does not trust the local HTTPS certificate, run `dotnet dev-certs https --trust` once.

At startup in every environment, SolarFit seeds missing reference data and roles. It creates the administrator from `SeedAdmin:Email` and `SeedAdmin:Password`; the sample email in `appsettings.json` is `admin@solarfit.local`. The password is intentionally not stored in the repository. If it is not configured, the app logs a warning and skips creating that account. Pending Entity Framework migrations are applied automatically only in Development.

Configure an SMTP provider with `Smtp__Host`, `Smtp__Port` (default `587`), `Smtp__FromAddress`, `Smtp__Username`, and `Smtp__Password`. The provider must support STARTTLS. Keep the password in your hosting environment or local .NET user secrets. Without `Smtp__Host`, Identity saves messages under `App_Data/dev-emails` for local testing. Account confirmation is disabled by default. Verify delivery on the host before enabling `Identity__RequireConfirmedAccount`. Existing users must confirm their address through **Resend email confirmation** before Identity sends a password-reset email.

## Peer testing from the repo

From the repository root in PowerShell, replace the two example passwords with distinct test passwords before running these commands. Use a local SQL Server database for peer testing.

```powershell
dotnet user-secrets set "SeedDemo:OwnerPassword" "Replace-With-Owner-Test-Password1!" --project SolarFit/SolarFit.csproj
dotnet user-secrets set "SeedDemo:InstallerPassword" "Replace-With-Installer-Test-Password2!" --project SolarFit/SolarFit.csproj
dotnet user-secrets set "SeedDemo:Enabled" "true" --project SolarFit/SolarFit.csproj
dotnet run --project SolarFit/SolarFit.csproj --launch-profile https
```

Open the [local login page](https://localhost:7157/Identity/Account/Login) and use the password you set for each account.

| Role | Email | What to test |
| --- | --- | --- |
| Owner | `demo-owner@solarfit.example` | Create an assessment, run sizing, open the printable report, and share the assessment with the Installer. |
| Installer | `demo-installer@solarfit.example` | Open the shared assessment and submit a quotation for the Owner to review. |

The accounts are created at startup in Development only. They need neither self-registration nor an administrator. They start with no assessments and keep their existing passwords when the app restarts.

## Configuration

Configuration follows the standard ASP.NET Core providers: JSON files, user secrets in development, and environment variables. For example, SQL Server can be configured without editing a tracked file:

```powershell
$env:ConnectionStrings__SolarFitConnection = "Server=localhost;Database=SolarFitDb;Trusted_Connection=True;TrustServerCertificate=True"
```

Set administrator credentials the same way when deploying:

```powershell
$env:SeedAdmin__Email = "admin@example.com"
$env:SeedAdmin__Password = "Use-A-Secret-From-Your-Deployment-Store"
```

Use a production SQL Server connection and a deployment secret store outside local development. Apply migrations explicitly before starting another environment:

```powershell
dotnet tool restore
dotnet ef database update --project SolarFit/SolarFit.csproj --startup-project SolarFit/SolarFit.csproj
```

For a new hosted SQL Server database, apply [the schema script](deployment/database.sql) before starting SolarFit. For a hosted database that already has the first six migrations, apply [the equipment price source upgrade](deployment/update-equipment-price-sources.sql) before deploying the updated app. Run [the verification script](deployment/verify-database.sql) to confirm all seven migrations are listed. The first app startup adds the reference data and configured administrator.

## User roles and current features

- **Owner:** self-registration assigns the Owner role. Owners create, edit, and delete assessments; enter appliances and optional electricity bills; run sizing; compare estimates; choose a setup; and share or unshare an assessment with an Installer account.
- **Installer:** an administrator assigns this role outside the local demo setup. Installers can view assessments shared with their account, review sizing results, and submit quotations for the owner to review.
- **Administrator:** a seeded account can manage user roles at `/admin/users`. The Administration sidebar also lets administrators edit component prices and availability, add dated electricity rates for existing utilities, update sizing assumptions, and edit the appliance suggestions shown to owners.

Component price changes retain their price history, and reference-data changes are recorded in the audit log. Owners can open a printable sizing report from the comparison page. SolarFit also does not perform roof or shading analysis, structural/electrical design, equipment integration, purchases, bookings, or net-metering applications. Estimates are preliminary and are not a licensed system design.

## Main owner workflow

1. Register or sign in, then create an assessment for a place.
2. Record whether it has a grid connection, its utility, and (when applicable) how often brownouts occur.
3. Add appliances with typical or measured watts, quantity, hours per day, use period, and whether each load is essential. Optionally enter monthly bill totals to compare against the load profile.
4. Run sizing. SolarFit computes the applicable setups using the active component catalog, utility rate, and current system parameters.
5. Review equipment sizing and warnings, then compare lifetime costs, savings, payback, and the suggested setup. Run sizing again after changing the assessment or appliance list.
6. Optionally share the assessment with an existing Installer account. The installer can review it until the owner removes access.

## Project map

```text
SolarFit/Controllers/       MVC routes and access checks
SolarFit/Areas/Identity/    Registration, login, and account pages
SolarFit/Services/          Sizing, financial projection, access, and data loading
SolarFit/Models/            EF entities and domain enums
SolarFit/Data/              DbContext, startup seeding, and migrations
SolarFit/ViewModels/        Data passed between controllers and Razor views
SolarFit/Views/              MVC Razor pages
SolarFit/wwwroot/            CSS, JavaScript, and static assets
SolarFit.Tests/              xUnit tests for sizing and financial calculations
docs/architecture.md         Request flow, data model, and calculation notes
```

## Build and tests

```powershell
dotnet build SolarFit.slnx
dotnet test SolarFit.slnx
```

For the design and calculation flow, see [docs/architecture.md](docs/architecture.md).

For the complete BRD, SRS, FRS, requirements traceability, test design, and setup reference, see the [editable project documentation](docs/SolarFit_Project_Documentation.md) or the [submission-ready PDF](docs/SolarFit_Project_Documentation.pdf). The report uses the instructor-provided title and description and marks implementation gaps against that scope.

For the Phase 1 walkthrough and CRUD narration, see the [SolarFit demo narrator's guide](docs/SolarFit_Phase1_Demo_Narrator_Guide.md).
