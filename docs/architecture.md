# SolarFit architecture and calculation notes

This document describes the current implementation. The main entry points are `Program.cs`, the MVC controllers, `SizingRunService`, `SizingService`, and `FinancialService`.

## Application shape

SolarFit is a server-rendered ASP.NET Core MVC application. Controllers authorize requests, load data through Entity Framework Core, call domain services, and pass view models to Razor views. ASP.NET Core Identity handles accounts, password hashing, sign-in cookies, and roles. The database provider is SQL Server.

```mermaid
flowchart LR
    Browser[Owner, Installer, Administrator] --> MVC[Controllers and Razor views]
    MVC --> Identity[ASP.NET Core Identity]
    MVC --> Access[AssessmentAccessService]
    MVC --> Run[SizingRunService]
    Run --> Sizing[SizingService]
    Run --> Finance[FinancialService]
    MVC --> EF[Entity Framework Core]
    Run --> EF
    EF --> DB[(SQL Server)]
```

### Code areas

- `Controllers/` contains the landing page/dashboard, assessments, appliance actions, sizing, and administrator user-role actions.
- `Areas/Identity/Pages/` contains the app's customized registration, login, confirmation, and account pages.
- `Services/AssessmentAccessService.cs` centralizes owner-versus-installer visibility rules.
- `Services/SizingRunService.cs` loads an assessment, current parameters, the applicable utility rate, and catalog components; calls the calculation services; and persists the latest results.
- `Services/SizingService.cs` computes load, equipment requirements, and component counts.
- `Services/FinancialService.cs` computes generation, energy use, costs, projections, payback, and a recommendation.
- `Data/SolarFitContext.cs` defines the EF Core schema and relationships. `Data/Migrations/` contains schema history.
- `Data/DbInitializer.cs` runs at startup in every environment. It applies migrations only in Development, ensures roles exist, adds missing system parameters, seeds each other reference table only when it is empty, and creates the configured administrator if credentials are present.
- `Services/DevFolderEmailSender.cs` is the registered Identity email sender in every environment. It writes confirmation and password-reset mail as HTML files; no production mail provider is configured. Replace it before enabling those mail-dependent flows in a deployment.

## Roles and access

| Role | Current access |
| --- | --- |
| Owner | Manages own assessments and inputs, runs sizing, chooses a setup, and controls installer shares. |
| Installer | Views only assessments shared with that account and their results. Mutations are restricted to owners. |
| Administrator | Views user accounts and switches non-administrator accounts between Owner and Installer. |

Assessment access is checked by `AssessmentAccessService`. Unauthorized assessment lookups generally return Not Found so the route does not disclose whether another user's assessment exists. Admin component, rate, parameter, and appliance-reference routes are present but currently render a planned-feature placeholder.

## Request and sizing flow

1. An Owner creates an assessment with grid connection and utility details, and optionally a brownout frequency.
2. Appliance entries record watts, quantity, hours per day, use period, and whether the appliance is essential. Bill records are optional comparison inputs.
3. A sizing request is accepted only for an assessment owned by the signed-in user. `SizingRunService` validates the appliance list and requires the inputs needed for the selected configuration. For a grid-connected place it loads the latest effective rate for that utility; missing rates or parameters stop the run with a message.
4. The calculation services size all configurations applicable to the place. A grid-connected place can compare grid-tied, hybrid, and off-grid; a place without a grid connection is sized as off-grid only. Hybrid is omitted when backup hours are zero or no appliance is marked essential.
5. The current parameter values, chosen components, rate values, sizing outputs, and year-by-year projections are stored with the result. A parameter snapshot preserves the assumptions used for that run. Changes to appliances or sizing settings can mark results as outdated; a new run replaces prior sizing results for that assessment. Changing reference data such as a rate or component does not automatically invalidate existing results, so run sizing again to use updated reference data.
6. Owners and shared Installers can view results and comparisons. Only the Owner can run sizing again or choose a setup.

Bill comparisons calculate monthly kWh from the entered appliance profile and warn when the configured deviation threshold is exceeded. The warning does not change the sizing inputs or output.

## Calculation summary

All formulas use the current system-parameter values and selected/active components. The seeded values in `Data/SeedData.cs` are explicitly marked as samples.

### Load and equipment sizing

- Daily energy: `sum(watts × quantity × hours per day)`.
- Night energy includes Nighttime and Continuous appliances.
- Peak demand: connected watts (`sum(watts × quantity)`) multiplied by the simultaneity factor.
- Required PV array: daily Wh divided by `(peak sun hours × performance ratio)`. Panel count rounds up to whole panels.
- Off-grid battery energy is night energy multiplied by days of autonomy. Hybrid battery energy is essential connected watts (adjusted by simultaneity) multiplied by backup hours.
- Required battery capacity accounts for depth of discharge, battery efficiency, and inverter efficiency. Battery count accounts for series units needed to reach system voltage and rounds up to whole strings.
- Required inverter rating is the larger of peak demand times the safety margin or the largest motor's running watts times the surge factor.
- Unless the Owner has selected a preferred panel or battery, those components are selected by lifetime catalog cost. Inverters are selected from active, suitable models by lifetime cost.

These are simplified estimates based on entered appliance loads and configured assumptions. They do not model site shading, roof layout, detailed wiring, or professional electrical design.

### Financial projection and recommendation

- First-year generation is installed array kWp × peak sun hours × 365 × performance ratio. Generation degrades each subsequent year by the configured annual percentage.
- Grid-tied generation first offsets the modeled daytime load; surplus is valued at the export credit. Hybrid generation can also charge a modeled battery for night use, subject to efficiency and capacity. An assessment with no grid connection has no bill savings. An off-grid option compared for a grid-connected place receives no export credit and counts generation up to the modeled total load as self-consumed.
- Initial cost is component cost plus installation percentage. Each projected year includes maintenance; equipment replacements are charged at the current catalog price when their expected life is exceeded. Retail and export rates escalate by the configured annual rate.
- Payback is the first year cumulative position becomes positive, including initial, maintenance, and replacement costs. No payback within the configured system life is represented as unavailable.
- Without a grid connection, the recommendation is off-grid. With frequent brownouts, hybrid is suggested when it pays back no later than grid-tied (or grid-tied has no payback). Otherwise SolarFit prefers the soonest payback, with lifetime position as a tie-breaker; if none pays back, it picks the least expensive setup.

The recommendation is decision support, not a guarantee of savings or a substitute for an installer/site assessment.

## Data entities

The main aggregate is `Assessment`, owned by an Identity user. It contains appliance entries and bill records, and can have installer shares and sizing results. A sizing result references component records and owns year-by-year financial projections. It also records the rate and parameter snapshot used for that calculation.

The EF model also contains component catalog, electricity rate, system parameter, price-history, quotation, and audit-log entities. In the current UI, reference records are seeded at startup, but the administrator catalog maintenance pages remain placeholders; quotation, price-history, and audit-log workflows are not implemented.

## Routes of interest

| Route | Purpose |
| --- | --- |
| `/` | Public landing page or signed-in role dashboard. |
| `/identity/account/register`, `/identity/account/login` | Account registration and sign-in (Razor Pages). |
| `/assessments` | Owner's assessments or Installers' shared assessments. |
| `/assessments/create`, `/assessments/details/{id}` | Create an assessment or view/edit its inputs (Owner mutations only). |
| `/sizing/compute/{assessmentId}` | POST to compute or refresh an Owner's sizing. |
| `/sizing/result/{assessmentId}`, `/sizing/compare/{assessmentId}` | View stored sizing results or financial comparisons. |
| `/admin/users` | Administrator user and role management. |

## Tests

`SolarFit.Tests` contains xUnit unit tests for sizing and financial service formulas. Run them from the repository root with `dotnet test SolarFit.slnx`.

For the complete requirements, use cases, traceability matrix, test designs, and deployment reference, see [SolarFit Project Documentation](SolarFit_Project_Documentation.md) and its [PDF version](SolarFit_Project_Documentation.pdf).
