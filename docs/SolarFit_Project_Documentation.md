# SolarFit Project Documentation

## Business Requirements Document, Software Requirements Specification, and Test Design

| Submission field | Value |
| --- | --- |
| Document version | 1.1 |
| Prepared | 18 November 2026 |
| Documentation basis | Current SolarFit source, the ELDNET submission template, and the instructor-provided project statement |
| Project status | As-built prototype; administrator reference-data pages remain planned |
| Project title | SolarFit: A Web-Based Solar Power System Sizing and Savings Estimation System |
| Submission date | Not provided |
| Student or team | Not provided in the source materials |
| Course or section | ELDNET .NET Programming Module 1, as named in the supplied template |
| Instructor | Not provided in the source materials |

### Instructor-provided project statement

The title and description below are transcribed verbatim from the instructor-provided project statement. The remaining sections document the current SolarFit implementation and identify gaps against that proposed scope. Student or team and instructor names were not provided.

[[PAGEBREAK]]

## Document map

1. Project overview
2. Business requirements document
3. Software requirements specification
4. TESTQUA requirements and test design
5. Development and deployment reference
6. Glossary and source inventory

## Submission roadmap

The supplied template lists the following course checkpoints. These dates are reproduced from that template and are not independently verified.

| Phase | Due date | Submission or demonstration stated in template |
| --- | --- | --- |
| Phase 1 | 18 November 2026 | BRD and SRS sections, process flows, requirements, supporting diagrams, and Checkpoint 1 UI and CRUD progress video |
| Phase 2 | 30 November 2026 | Checkpoint 2 demonstration of progress on major approved features |
| Phase 3 | 9 December 2026 | Checkpoint 3 demonstration of further progress and response to prior feedback |
| Phase 4 | 14 December 2026 | Final presentation and demonstration of the completed project and supporting documentation |

# 1 Project Overview

## 1.1 Approved project title

SolarFit: A Web-Based Solar Power System Sizing and Savings Estimation System

## 1.2 Approved project description

A web-based system developed using ASP.NET Core MVC (.NET 10) that helps households and establishments determine the power needs of their users. Users encode their appliances, power ratings, and daily usage hours, and the system computes their estimated energy consumption and peak demand, then recommends the required solar panel capacity, battery storage, and inverter size. It also estimates the system cost, monthly savings, and payback period, and generates a printable recommendation report.

**As-built comparison:** The application implements appliance-load capture, energy and peak-demand calculations, equipment sizing, total cost, first-year and annual savings projections, payback, and a configuration recommendation in the comparison view. The source does not show a dedicated printable recommendation-report export or a monthly savings figure, so those proposal items remain implementation gaps. The rest of this report records the current behavior and status.

## 1.3 Problem or opportunity addressed

The application supports a repeatable way to collect a household or small-business load profile and compare preliminary solar configurations using a common set of assumptions. It also gives an Owner a place to retain assumptions and results and to share the same case with an Installer.

The repository does not include field research, customer interviews, or baseline measurements of the process SolarFit is intended to improve. The business need above is therefore derived from the implemented workflow and the About page, not from independently validated user research.

## 1.4 Intended users and stakeholders

| User or stakeholder | Need or interest | Current involvement |
| --- | --- | --- |
| Owner | Record a place's loads, understand preliminary system options and costs, and control access to the assessment | Creates and manages owned assessments, runs sizing, chooses a setup, and shares or revokes Installer access |
| Installer | Review an Owner-authorized load profile and system comparison | Receives read-only access to assessments shared with the Installer's account |
| Administrator | Manage account roles and, in the intended broader system, maintain approved reference values | Current UI supports user-role management; catalog and assumption maintenance pages are placeholders |
| Project team | Implement, document, and maintain the web application | Maintains source, database migrations, sample data, and tests |
| Instructor or reviewer | Assess whether the project and its evidence meet the course submission requirements | Reviews the approved scope, implementation, and test evidence; identity not supplied |

## 1.5 Project objectives

| Objective ID | Objective | How achievement is shown |
| --- | --- | --- |
| OBJ-01 | Capture a named place, grid connection, utility, brownout frequency, and appliance profile | An Owner can save an assessment and appliance rows; incomplete load data prevents sizing with a specific message |
| OBJ-02 | Calculate preliminary equipment requirements for each applicable solar configuration | Results show load, array, battery, and inverter estimates; a no-grid assessment is sized off-grid only |
| OBJ-03 | Compare cost, monthly savings, and payback and provide a printable recommendation report | Comparison shows total cost, first-year and annual projections, payback where reached, and a recommendation; monthly savings and dedicated print/export remain gaps |
| OBJ-04 | Let Owners share assessments with Installer accounts while retaining control | An Installer can view a shared assessment; the Owner can revoke access; Installer mutations are refused |
| OBJ-05 | Provide role-protected user administration | An Administrator can switch a non-administrator account between Owner and Installer |
| OBJ-06 | Keep the calculation basis visible and test calculation logic | Sizing results retain a parameter snapshot; the repository contains 66 xUnit unit-test methods for sizing and financial logic |

## 1.6 Project scope summary

SolarFit currently includes Identity registration and login, Owner assessments and appliance records, optional bill comparisons, Owner-controlled sharing with Installers, solar sizing, financial projections, results and comparison views, and administrator user-role management. It uses SQL Server through Entity Framework Core and seeds Philippine sample data. It displays yearly financial projections; the dedicated monthly savings amount and printable report/export stated in the proposal are not implemented in the current UI.

The current application does not include a functioning catalog editor, utility-rate editor, engineering-parameter editor, or appliance-reference editor. Quotation, price-history, and audit-log entities exist without user-facing workflows. SolarFit does not replace a site survey or professional engineering design.

# 2 Business Requirements Document

## 2.1 Background and business need

### Current situation

The codebase contains a working server-rendered prototype. It defines Owner, Installer, and Administrator roles and provides assessment, sizing, comparison, and role-management flows. No production deployment, operational process, customer study, or measured service baseline was supplied for this review.

### Business need

The application provides a shared digital record for appliance assumptions and preliminary solar comparisons. The calculation is repeatable for the same inputs and stored assumptions. An Owner can share that record with an Installer instead of re-entering the case in a separate workflow.

The usefulness of the estimate depends on the accuracy and currency of appliance entries, catalog prices, utility rates, and engineering assumptions. The current seed values are marked as samples. The current UI has no workflow for maintaining those values, so production use requires a controlled data-maintenance process outside the application.

## 2.2 Stakeholders

| Stakeholder or role | Interest or need | Responsibility or involvement |
| --- | --- | --- |
| Owner | Private assessment data, understandable sizing, and financial comparison | Supplies inputs, reviews results, controls shares, and decides whether to seek professional advice |
| Installer | View the cases shared with their account | Reviews owner-supplied inputs and estimates; cannot edit the assessment in the current app |
| Administrator | Correct account roles and trusted reference data | Manages Owner and Installer roles; catalog-data maintenance is an identified gap |
| Project team | Correctness, maintainability, and clear project evidence | Maintains the application, seed values, migrations, and test suite |
| Instructor or reviewer | Requirements traceability and evidence of implementation | Reviews the project against the approved proposal and course rubric |
| Hosting or database operator | Availability, access control, backups, and recovery | No operational role or service-level responsibility is configured in the source repository |

## 2.3 Business objectives and success measures

| Objective ID | Business objective | Success measure or target | How measured |
| --- | --- | --- | --- |
| OBJ-01 | Keep the load and site assumptions in one assessment | One Owner can save grid details and at least one complete appliance row; invalid or incomplete loads are identified before sizing | TC-01, TC-02, TC-11 |
| OBJ-02 | Produce comparable preliminary system options | A grid-connected assessment produces up to three applicable configurations; a no-grid assessment produces off-grid only | TC-03, TC-04, TC-13 |
| OBJ-03 | Estimate cost, monthly savings, and payback and provide a printable recommendation report | A report presents all required financial measures and can be printed; current annual projections are present, while monthly savings and dedicated print/export remain gaps | TC-06, TC-07, TC-14, TC-20 |
| OBJ-04 | Enable owner-controlled installer review | A shared Installer can view the case; after revocation the same account can no longer view it | TC-10, TC-11 |
| OBJ-05 | Keep account permissions role-based | Only an Administrator can change Owner or Installer roles, and disallowed roles cannot perform protected writes | TC-15, TC-18 |
| OBJ-06 | Retain calculation context and verify math | Each saved result includes parameter snapshot data; unit tests assert hand-calculated expected outputs | TC-06, TC-13, TC-17; source contains 66 test methods, execution not established here |

## 2.4 Scope

| In scope in the current application | Out of scope or not implemented |
| --- | --- |
| Registration, sign-in, and Owner, Installer, Administrator roles | Real SMTP or transactional email delivery |
| Assessment creation, viewing, editing, and deletion by its Owner | Working administrator CRUD pages for component, rate, parameter, and appliance catalogs |
| Appliance add, edit, and remove, including energy-use period and essential/motor flags | Installer quotation entry, quote attachment upload, and quotation comparison workflow |
| Optional monthly electricity bill entry and comparison warning | Price-history editing and audit-log management UI |
| Owner-controlled read-only Installer sharing | Public REST API, inverter/sensor integration, or automatic utility tariff lookup |
| Grid-tied, hybrid, and off-grid estimates where applicable | Roof, shading, structural, wiring, and licensed electrical design |
| Stored sizing result, parameter snapshot, financial projection, comparison, and setup choice | Purchasing, booking, net-metering application, and guaranteed savings |
| Administrator assignment of Owner and Installer roles | Documented production hosting, backups, disaster recovery, and service levels |

## 2.5 Business requirements

Priorities describe the current product baseline: **Must** is central to the implemented workflow or safe interpretation; **Should** is important but incomplete or operationally dependent; **Could** is a future capability. Status describes code observed in the repository, not acceptance by an instructor.

| BR ID | Business requirement | Priority | Rationale or source and as-built status | Acceptance measure |
| --- | --- | --- | --- | --- |
| BR-01 | The solution shall let an Owner describe a place and its appliance load in one assessment. | Must | Owner forms, appliance controller, and assessment model; implemented | Owner saves grid status, required utility details, and appliance entries; empty or incomplete load cannot be sized |
| BR-02 | The solution shall estimate equipment for configurations applicable to the place. | Must | SizingService and SizingRunService; implemented | Grid-connected cases can show grid-tied, hybrid when applicable, and off-grid; no-grid cases show off-grid only |
| BR-03 | The solution shall estimate total system cost, monthly savings, and payback and provide a printable recommendation report. | Must | FinancialService and Compare view implement cost, annual savings projections, payback, and recommendation; monthly savings and dedicated print/export are gaps | The recommendation report presents total cost, monthly savings, payback, and the recommended setup and can be printed |
| BR-04 | The Owner shall control which Installer accounts may review an assessment. | Must | Assessment sharing and access service; implemented | Owner can share with an existing Installer and revoke access; that Installer's view is restricted to shared cases |
| BR-05 | Administrators shall manage user account roles. | Must | AdminController user-role endpoint; implemented | Administrator can switch non-administrator users between Owner and Installer; role-changing request by another role is rejected |
| BR-06 | Reference values used for estimates shall be maintainable and attributable to trustworthy local data. | Must | SeedData explicitly labels sample values; admin catalog pages remain placeholders | Before production estimates are relied on, a controlled process replaces sample rates, prices, and assumptions with dated, sourced values; current UI does not meet this requirement |
| BR-07 | Results shall retain enough context to explain the estimate later. | Must | SizingResult stores rate values and parameter snapshot; implemented for generated results | Result records include computed time, selected catalog references, rates, warnings, and a serialized parameter snapshot |
| BR-08 | For a grid-connected case, battery configurations shall be flagged as financially unjustified when they do not pay back within service life or pay back later than grid-tied. | Must | Existing business-rule identifier in FinancialService and test suite; implemented | Comparison explains the not-justified condition using the configured service life and payback years |
| BR-09 | The solution shall present its output as a preliminary estimate with material limits visible. | Must | About page and estimate language; implemented as product disclosure | Users can reach a disclosure that results do not replace site analysis or licensed design |

## 2.6 Business process and flow

**Process name:** Owner assessment through sizing and installer review. The diagram represents the current application path and its main validation branch.

[[FIGURE_PROCESS]]

The Owner creates an assessment, enters appliances, and may enter bills. A sizing request is rejected when there are no appliances, required watts or hours are missing, or hours are outside 0 to 24. For grid-connected cases, SolarFit also needs a current rate for the selected utility. A missing rate, required parameter, or usable catalog item prevents a complete calculation or produces a warning as defined by the service.

When the inputs are usable, the application sizes applicable configurations, calculates the financial projections, and saves the latest results with a snapshot of system parameters. The Owner reviews results and can choose a configuration. Sharing is optional and grants an existing Installer account read-only access. The Owner can later revoke that share.

## 2.7 Assumptions, constraints, and risks

| Type | Description | Impact or response |
| --- | --- | --- |
| Assumption | Appliance watts, quantity, hours, use period, and essential status represent the place reasonably well | Incorrect inputs change the load profile and all derived results; review entries and optional bill comparisons |
| Assumption | Database contains the needed system parameters, active components, and, for grid cases, a current utility rate | Startup seeds sample data; missing keys or rates stop sizing with an error |
| Constraint | SQL Server is required; the default development connection uses LocalDB | Configure a suitable SQL Server connection for other environments |
| Constraint | Pending migrations run automatically only in Development | Apply migrations explicitly before starting another environment |
| Risk | Seeded component prices, rates, and parameters are illustrative samples | Do not rely on estimates until a controlled data process replaces them with current, sourced values |
| Risk | Admin catalog pages are placeholders | Admin users cannot maintain reference data through the current UI; a database maintenance process is currently required |
| Risk | Identity mail sender writes local HTML files in every environment | Replace the sender before enabling mail-dependent account flows in deployment |
| Risk | Model omits site-specific engineering and detailed design | State preliminary status and require an Installer or qualified professional to assess the site |
| Risk | Production hosting, data backup, recovery, and browser support targets are not specified | Establish operational requirements before deployment |

## 2.8 Business acceptance

| Acceptance ID | Condition for acceptance | Approver or evidence |
| --- | --- | --- |
| BA-01 | Owner can create an assessment, save a valid load profile, and see a useful validation message when sizing inputs are incomplete | Product demonstration and TC-01, TC-02, TC-11 |
| BA-02 | Applicable configurations show equipment estimates and warnings for unavailable catalog choices | Result-page demonstration and TC-03, TC-04 |
| BA-03 | A recommendation report presents total cost, monthly savings, payback, and recommendation, and can be printed; comparison explains battery financial justification | Report and comparison demonstration; TC-06, TC-07, TC-14, TC-20 |
| BA-04 | Installer visibility is limited to shared assessments and becomes unavailable after unsharing | Owner/Installer role demonstration and TC-10 |
| BA-05 | Administrator role changes are protected and take effect in a reasonable cookie refresh interval | Administrator demonstration and TC-15 |
| BA-06 | Sample data is replaced and sourced before estimates are used for real purchasing or design decisions | Deployment data review; current code does not provide a catalog editor |
| BA-07 | The Project Overview title and description reproduce the instructor-provided project statement verbatim | Compare with the supplied project statement image |

# 3 Software Requirements Specification

## 3.1 System purpose and scope

### System purpose

SolarFit is a web application that stores solar assessment inputs, estimates system components for applicable topologies, projects financial outcomes, and lets Owners share results with Installer accounts.

### System boundary

The application includes a browser-facing ASP.NET Core MVC/Razor interface, ASP.NET Core Identity, application services, Entity Framework Core persistence, and a SQL Server database. It uses reference values stored in the database and seeded by the application. It does not connect to an external tariff service, email server, inverter, sensor, payment provider, or public API. The configured email sender writes message files to disk.

SolarFit does not evaluate site shading, roof suitability, structural capacity, detailed wiring, code compliance, or construction scope. It does not provide a guaranteed savings estimate, quotation, or licensed design.

## 3.2 User classes and operating environment

| User class or role | Typical goals and permissions | Environment or device |
| --- | --- | --- |
| Owner | Creates and manages owned assessments, runs sizing, changes component preferences, chooses a result, and controls shares | Web browser; supported browser/version matrix is not documented |
| Installer | Reads assessments shared with the Installer account and reviews stored results | Web browser; read-only application permissions |
| Administrator | Views accounts and changes non-administrator accounts between Owner and Installer | Web browser; administrator-only `/admin/users` area |
| Developer or operator | Configures SQL Server, secrets, migrations, and sample data | .NET 10 SDK and SQL Server; LocalDB is the default development connection |

The project targets `net10.0`. The MVC application uses SQL Server through Entity Framework Core 10.0.14 packages. The test project uses xUnit 2.9.3 and Microsoft.NET.Test.Sdk 17.14.1. The application formats output and input using `en-PH` culture.

## 3.3 System context and interfaces

| Interface or external system | Information exchanged | Direction and notes |
| --- | --- | --- |
| Owner browser | Registration data, assessment details, appliance rows, bills, shares, and requests | Browser to web app over HTTP/HTTPS; application generates server-rendered pages |
| Installer browser | Requests and views for assessments shared with the signed-in Installer | Read access through authenticated web routes |
| Administrator browser | Account list and role-change requests | Role-protected web routes; catalog links lead to placeholders |
| SQL Server | Identity records, assessments, inputs, rates, components, parameters, results, projections, and shares | Read/write through Entity Framework Core |
| Application file system | Identity confirmation and password-reset email content | Web app writes HTML files under `App_Data/dev-emails` by default; no mail server is configured |
| External utility, installer, or solar data service | None | Values are entered or seeded; no external service integration exists |

[[FIGURE_CONTEXT]]

## 3.4 Functional requirements

The following requirements describe current behavior. **Implemented** means corresponding source behavior exists; it is not evidence that an instructor or end user accepted it. The `SRS-FR-04`, `SRS-FR-06`, `SRS-FR-07`, and `SRS-FR-09` identifiers are retained because they appear in current source comments. `SRS-FR-06` and `SRS-FR-07` are also referenced by result-view and persistence code.

| SR ID | Requirement statement | Priority | Acceptance criteria and current status |
| --- | --- | --- | --- |
| SRS-FR-01 | The system shall let a visitor register with a unique email, full name, password, and optional location, then assign the Owner role. A registered user shall be able to sign in and sign out. | Must | Duplicate email is rejected by Identity; a new account is in Owner role; sign-in succeeds with valid credentials. Implemented. Email confirmation defaults to off. |
| SRS-FR-02 | The system shall let an Owner create, list, search, view, edit, and delete only that Owner's assessments. | Must | A name is required and limited to 100 characters; another user's assessment is not returned as accessible. Implemented. |
| SRS-FR-03 | The system shall let an Owner add, edit, and remove appliance entries on an owned assessment. | Must | Appliance name is required, 80 characters maximum; watts may be left blank until completion but, when supplied, must be greater than zero; quantity is at least one; hours are from 0 to 24. Implemented. |
| SRS-FR-04 | After sizing, the system shall let the Owner choose a configuration that has a saved result for that assessment. | Must | Valid saved configuration is stored; unknown or unsized configuration is rejected. Installer cannot choose. Implemented. |
| SRS-FR-05 | The system shall let an Owner enter and remove optional monthly bill records for an owned assessment. | Should | Month, kWh, and amount are validated; future months and duplicate months are rejected. Bill comparisons warn when profile deviation exceeds the configured threshold. Implemented. |
| SRS-FR-06 | The system shall persist sizing measurements and references to the catalog components used for each computed configuration. | Must | Each saved result records sizing values, component identifiers when available, warnings, calculation time, and its assessment link. Implemented. |
| SRS-FR-07 | The system shall show the system parameters used for a saved sizing result. | Must | Result view reads the stored parameter snapshot and presents its values, units, and descriptions. Implemented. |
| SRS-FR-08 | The system shall let an Owner share an assessment with an existing Installer account and later remove that Installer's access. | Must | Non-Installer email is refused; duplicate shares are not duplicated; installer sees only cases shared with that account. Implemented. |
| SRS-FR-09 | The system shall show stored configurations side by side with system cost, monthly savings, payback, and a recommendation. | Must | Comparison includes total cost, first-year and annual savings projections, payback, recommendation, and battery justification. Monthly savings are not shown; partially implemented. |
| SRS-FR-10 | The system shall restrict account-role changes to Administrators and permit assignment only between Owner and Installer for non-administrator accounts. | Must | Invalid roles return a bad request; administrator accounts cannot be changed through this page; changed security stamp invalidates old role claims on refresh. Implemented. |
| SRS-FR-11 | The system shall show a public landing page to visitors and a role-appropriate dashboard to signed-in users. | Should | Dashboard counts and recent assessment lists are loaded from the database. Implemented. |
| SRS-FR-12 | The system shall provide Administrator workflows to create, update, deactivate, or review components, electricity rates, parameters, and appliance reference records. | Must for production data governance | Current routes display Phase 7 placeholders. Not implemented; no catalog CRUD acceptance can pass in the current UI. |
| SRS-FR-13 | When a sizing-relevant assessment input or appliance changes, the system shall mark a computed result outdated and allow an Owner to recompute it. | Must | Status becomes Outdated after changes to grid/utility/backup inputs or appliance rows; recomputation replaces the latest saved results. Implemented. Bill-only changes update the assessment timestamp but do not alter sizing status. |
| SRS-FR-14 | The system shall reject a sizing run with a clear error when the load, required parameter values, required grid rate, or active solar-panel catalog prerequisite is missing. | Must | Errors are returned to the Owner's assessment details; missing optional battery or inverter fits may instead produce warnings. Implemented. |
| SRS-FR-15 | The system shall generate a printable recommendation report containing the assessment summary, recommended configuration, sizing results, total cost, monthly savings, and payback period. | Must | No dedicated report or print/export flow is present in the current UI. Not implemented. |

### Sizing and financial behavior

The SizingRunService validates the profile, reads current database parameters and the latest effective rate for the utility, loads components, invokes the sizing and financial services, and persists the new results. A grid-connected assessment can size grid-tied, hybrid, and off-grid. A no-grid assessment sizes off-grid only. Hybrid is omitted when backup hours are zero or no appliance is marked essential.

The system computes daily energy as the sum of watts multiplied by quantity and hours. Night energy counts Nighttime and Continuous entries. Peak demand is connected watts multiplied by the simultaneity factor. Required array watts peak is `daily Wh / (peak sun hours × performance ratio)`; panel counts round up. Off-grid battery energy is night energy multiplied by days of autonomy. Hybrid battery energy is essential connected load, adjusted by simultaneity, multiplied by backup hours. Required battery capacity accounts for depth of discharge and battery and inverter efficiency. Required inverter rating is the greater of adjusted peak demand or largest motor watts times the surge factor.

Unless the Owner selects a preferred panel or battery, the sizing service selects by lifetime catalog cost. Inverters must support the selected configuration and meet or exceed calculated demand; the lowest lifetime-cost suitable option is used. Missing component or inverter options can produce result warnings.

Annual generation uses installed array kWp, peak sun hours, 365 days, and performance ratio. The model applies annual generation degradation and utility-rate escalation. Grid-tied energy offsets the modeled daytime load; surplus uses the export credit. Hybrid may use battery capacity to shift surplus into modeled night load. Off-grid configuration self-consumes modeled generation up to the full load and has no export. A no-grid assessment has no bill savings. Initial cost includes equipment plus installation percentage; annual costs include maintenance and replacement at current catalog price in replacement years. Payback is the first year cumulative position becomes positive (BRULE-02).

With no grid connection, the recommendation is off-grid. With sometimes/often brownouts, hybrid is preferred when it pays back and is no later than grid-tied or grid-tied has no payback (BR-08). Otherwise the system selects the earliest payback, then greatest final cumulative position. If no setup pays back, it selects the lowest initial total cost.

## 3.5 Nonfunctional requirements

| Category | Requirement or measurable target | Verification method | Current status |
| --- | --- | --- | --- |
| Performance | Sizing 50 appliance entries completes in under 3 seconds in the unit-test process (legacy identifier `SRS-NFR-01`) | Run `Size_FiftyAppliancesFinishesWellUnderThreeSeconds` | Test exists; not executed for this report; this is not an end-to-end web performance SLA |
| Calculation correctness | Sizing and financial service outputs match hand-calculated expected values within test tolerances (legacy identifier `SRS-NFR-02`) | Run xUnit service tests and inspect assertions | 66 unit tests exist across the two test classes; execution not established here |
| Authorization | Owner mutation endpoints reject requests by Installers and users who do not own the target assessment; admin endpoints require Administrator | System tests for direct URL and POST requests for each role | Role attributes and ownership checks exist; end-to-end security tests are not in the test project |
| Request integrity | State-changing MVC actions validate anti-forgery tokens | Inspect action filters and attempt missing/invalid token POSTs | Tokens are applied to state-changing controller actions; system test not recorded |
| Identity | User email is unique; passwords are handled through ASP.NET Core Identity password APIs | Identity validation tests and database inspection | Identity is configured; registration calls `UserManager.CreateAsync` |
| Localization | Monetary and numeric display/input use `en-PH` request culture | Render representative currency/decimal values with supported culture | Configured in request localization; broader locale support is not present |
| Reliability and recovery | No availability, backup interval, restore time, or recovery-point target is specified | Define operational targets and run backup/restore exercise before deployment | Not specified in repository |
| Compatibility | Application targets .NET 10; supported browser versions are not specified | Browser matrix testing before release | Runtime target is explicit; browser compatibility is unverified |
| Accessibility | No conformance target or accessibility audit is recorded | Keyboard, label, contrast, and screen-reader review | Not verified in repository |
| Maintainability | Calculation logic is separated into database-independent sizing and financial services | Review service boundaries and unit-test coverage | Implemented; maintainability metric is not specified |
| Privacy | Assessment visibility is limited to Owner and explicitly shared Installer; account and assessment deletion behavior follows Identity/EF relationships | Role-based visibility tests and account deletion test | Access service and relationships exist; production privacy workflow and data retention policy need review |

## 3.6 Data requirements

Enums are stored as text names through EF Core conventions. Dates are application local `DateTime` values. Money fields use decimal database types; energy and equipment measurements use `double` unless noted.

| Data entity | Main fields and format | Validation or rule |
| --- | --- | --- |
| ApplicationUser and Identity records | Unique email, full name up to 100 characters, optional location up to 150 characters, Identity password hash and role membership | Registration assigns Owner; email uniqueness is enabled; passwords are submitted to Identity's password APIs |
| Assessment | Owner ID, name up to 100 characters, grid connection, utility, brownout frequency, backup hours, chosen configuration, status, timestamps, optional panel and battery IDs | Utility and brownout answer are required only when grid connected; no-grid assessment has no utility/brownout and is set to off-grid |
| ApplianceEntry | Name up to 80, optional watts, integer quantity, optional hours/day, usage period, essential flag, motor flag | Quantity at least 1; supplied watts > 0; supplied hours 0 to 24; sizing also requires at least one entry and complete watts/hours |
| ApplianceReference | Name, typical watts, category, motor flag | Seeded list assists entry; current admin UI cannot edit it |
| BillRecord | Assessment ID, first day of month, kWh, amount paid as decimal(18,2) | Unique per assessment and month; future months rejected; kWh must be > 0; amount is non-negative; optional comparison only |
| Component | Type, brand, model, rating, unit price decimal(18,2), expected life, active flag, chemistry, nominal voltage, supported configuration | Rating > 0; expected life 1 to 50 years; rating unit is Wp for panels, Wh for batteries, W for inverters; inactive items are excluded except saved panel/battery selections |
| PriceHistory | Component, unit price decimal(18,2), effective date | Seeded with starting prices; no management UI |
| ElectricityRate | Utility, retail rate and export credit decimal(18,4), effective date | Sizing uses most recent effective rate for the assessment utility; data is seeded; no management UI |
| SystemParameter | Unique key, decimal(18,6) value, unit, description | Required parameter keys are read at run time; missing keys stop calculation; missing parameter additions are seeded at startup |
| SizingResult | Assessment, configuration, load and equipment figures, component IDs, warnings, costs, savings, rate values, parameter JSON snapshot, calculation time | New successful run replaces prior results for the assessment; parameter and rate snapshot supports explanation of that run |
| FinancialProjection | Sizing result, year, generation, savings, costs, cumulative position | One record per projected year for each setup; system-life period is configured |
| AssessmentShare | Assessment ID, Installer user ID, shared timestamp | Unique assessment/Installer pair; sharing is restricted to an existing Installer account |
| Quotation | Assessment, Installer, configuration, component sizes, price, validity, notes, optional attachment filename | Entity exists, but no submission or comparison workflow is implemented |
| AuditLog | User ID text, action, entity, entity ID, details, timestamp | Entity exists, but no management or reliable-write workflow is implemented in current UI |

The application seeds 20 engineering and financial parameter keys. They cover peak sun hours, performance ratio, simultaneity, inverter margin, motor surge, days of autonomy, battery depth of discharge by chemistry, battery and inverter efficiency, system voltage, annual degradation, rate escalation, maintenance and installation percentages, bill deviation, system life, backup hours, and continuous-load daytime share.

## 3.7 Use cases and user stories

| Use case ID and name | Primary actor | Preconditions | Main outcome |
| --- | --- | --- | --- |
| UC-01 Create an owner account | Visitor | Registration is enabled and database is available | Identity creates account, assigns Owner role, and signs user in when confirmation is not required |
| UC-02 Create and complete an assessment | Owner | Signed in as Owner | Assessment contains grid details and a complete appliance profile; optional bills can be added |
| UC-03 Size and compare configurations | Owner | Assessment is owned, load is complete, required rates and parameters exist | Latest sizing results and financial projections are saved and can be reviewed |
| UC-04 Share an assessment | Owner | Installer already has an account and Installer role | Installer can view shared assessment and stored results; Owner can revoke access |
| UC-05 Administer account roles | Administrator | Signed in with Administrator role | A non-administrator account changes between Owner and Installer |

### UC-01 Create an owner account

**Trigger:** Visitor submits registration. **Main path:** System validates full name, email, password, and confirmation; creates the Identity account; assigns Owner; sends the configured confirmation message; because confirmation is off by default, signs in the user and returns to the requested local URL. **Alternative:** Invalid fields or duplicate email return validation errors. If confirmation is enabled, a confirmation page is shown, but the current sender only writes a local HTML file. **Postcondition:** Account exists with Owner role.

### UC-02 Create and complete an assessment

**Trigger:** Owner chooses New assessment. **Main path:** Owner names the place and records grid status; if connected, Owner selects utility and brownout frequency; Owner adds appliances with watts, quantity, hours, use period, essential status, and motor status; Owner may enter a monthly bill. **Alternative:** Invalid values are rejected; missing watts/hours can be saved as incomplete but block sizing; a future or duplicate bill is rejected. **Postcondition:** Assessment is Draft or, if previously computed and sizing inputs change, Outdated.

### UC-03 Size and compare configurations

**Trigger:** Owner requests sizing. **Preconditions:** Owned assessment, one or more complete appliance entries, required database parameters, active relevant catalog items, and a current utility rate when grid-connected. **Main path:** System validates profile; loads current reference inputs; sizes applicable configurations; computes finance; replaces old results; saves parameter snapshot and projections; shows result page; Owner can navigate to comparison and choose a saved configuration. **Alternative:** Missing required input, rate, or parameter returns an error to assessment details; missing model fits can add warnings. **Postcondition:** Assessment status is Computed and latest results are stored, unless run fails.

### UC-04 Share an assessment

**Trigger:** Owner submits an Installer email on assessment details. **Preconditions:** Owner owns the assessment; account exists and has Installer role. **Main path:** System creates a unique share record and lists the Installer. **Alternative:** Missing/non-Installer account is rejected; duplicate share returns a notice. Owner can unshare later. **Postcondition:** Installer access exists only while share record exists.

### UC-05 Administer account roles

**Trigger:** Administrator posts a role change from user management. **Preconditions:** Administrator is signed in; target is not an Administrator. **Main path:** System validates requested Owner or Installer role, updates memberships, refreshes security stamp, and reports the new role. **Alternative:** Invalid role receives Bad Request; missing user receives Not Found; Administrator role is not changed here. **Postcondition:** Role claims are refreshed at next security-stamp validation interval, configured as one minute.

## 3.8 User interface and navigation

| Screen ID and name | Purpose | Actions or navigation | Related requirements |
| --- | --- | --- | --- |
| UI-01 Public landing | Explain SolarFit and show a live example generated from current database values | Register, sign in, About | SRS-FR-01, SRS-FR-11 |
| UI-02 Register and login | Create an Owner account or authenticate | Return to landing/dashboard | SRS-FR-01 |
| UI-03 Dashboard | Show Owner/Installer assessment counts and recent work, or Administrator counts and links | Open assessments or admin users | SRS-FR-10, SRS-FR-11 |
| UI-04 Assessment list and details | Search, create, edit, delete, inspect appliances and bills, manage shares | Open sizing results or edit inputs | SRS-FR-02, 03, 05, 08, 13 |
| UI-05 Sizing results | Display load, equipment, warnings, assumptions, bill checks, and component choices | Recompute, choose panel/battery, open comparison | SRS-FR-06, 07, 13, 14 |
| UI-06 Compare setups | Show cost, savings, projections, recommendation, and selected configuration | Choose a saved setup or return to results | SRS-FR-04, 09 |
| UI-07 Admin users | List users and change Owner/Installer role | Return to dashboard | SRS-FR-10 |
| UI-08 Admin reference pages | Show Phase 7 planned-feature placeholder for catalogs and parameters | Return to admin navigation | SRS-FR-12; not implemented |

[[FIGURE_NAVIGATION]]

Owners move from their assessment list into a case, its results, and setup comparison. Installers enter through the list of cases shared with them and have read-only access. Administrators can manage user roles; reference-catalog links currently lead to planned-feature placeholders.

## 3.9 CRUD and data handling

| Entity or record | Create | Read or view | Update | Delete | Validation and access rule |
| --- | --- | --- | --- | --- | --- |
| User | Registration; admin seed | User, roles, own profile | Owner profile; admin role | Export/deletion needs verification; custom fields lack `[PersonalData]` | Unique email; Identity password rules; self-registration assigns Owner |
| Assessment | Owner | Owner; shared Installer | Owner | Owner after confirmation; child rows cascade | Server checks owner; name required, max 100 |
| Appliance | Owner on owned case | Owner; shared Installer | Owner | Owner | Owner-only AJAX with anti-forgery; quantity >=1, hours 0-24 |
| Bill | Owner on owned case | Owner; shared Installer | None; remove and re-add | Owner | One per month; no future date; kWh >0; payment >=0 |
| Share | Owner shares existing Installer | Owner manages; Installer via share | None | Owner unshares | Unique pair; Installer role checked |
| Sizing result | Successful Owner sizing | Owner; shared Installer | Replaced by next successful run | Superseded or removed with assessment | Current rate/parameters used; run snapshot saved |
| Reference data | Startup seed | Used for estimates; count in admin dashboard | No UI editor | No UI editor | Production changes use a controlled database process |
| User roles | Admin user list only | Admin user list | Admin switches role | Identity/admin role flow | Admin account excluded from role-switch action |
| Quote, history, audit | No user-facing creation | No management UI | Not implemented | Not implemented | Entities only; workflows absent |

# 4 TESTQUA Requirements and Test Design

This section defines planned verification. Test cases below were designed from the current implementation and are not execution results. `SolarFit.Tests` contains 37 sizing and 29 financial `[Fact]` methods, 66 in total. No integration or browser automation test project is present in the source inventory. Test execution status for this report is Not Run.

## 4.1 Functional Requirements Specification

| FR ID | Source BR or SR ID | Functional requirement | Priority | Acceptance criteria | As-built status |
| --- | --- | --- | --- | --- | --- |
| FR-01 | BR-01; SRS-FR-01 | Register a user with valid details and create an Owner account; authenticate valid users | Must | New account has Owner role; duplicate email and invalid input are rejected | Implemented |
| FR-02 | BR-01; SRS-FR-02 | Create, list, search, view, edit, and delete an assessment for its Owner | Must | Owner sees own case; other user receives no assessment data; delete removes dependent case records | Implemented |
| FR-03 | BR-01; SRS-FR-03 | Add, edit, and remove appliance rows on an owned assessment | Must | Range validation is enforced; changes to sizing inputs mark computed results Outdated | Implemented |
| FR-04 | BR-02; SRS-FR-06, SRS-FR-14 | Validate load and calculate applicable equipment setups | Must | No-grid case produces off-grid; incomplete profile is rejected; missing catalog fits produce warnings | Implemented |
| FR-05 | BR-02; SRS-FR-04, SRS-FR-06 | Persist and display component choices and let Owner choose a saved configuration | Must | Only saved configurations can be chosen; Installer cannot change selection | Implemented |
| FR-06 | BR-03; BR-08; SRS-FR-09 | Project costs, savings, payback, battery justification, and recommendation | Must | Financial projections match formula assertions; monthly savings are shown; no-payback and no-grid outcomes are handled correctly | Partially implemented: cost, yearly projections, payback, and recommendation are present; monthly savings are not shown |
| FR-07 | BR-07; SRS-FR-07, SRS-FR-13 | Preserve parameter snapshot, rate, computation time, and latest result status | Must | Results expose snapshot; sizing input change flags stale result; next successful run replaces latest results | Implemented |
| FR-08 | BR-01; SRS-FR-05 | Record optional bills and compare profile monthly kWh with bill | Should | Future and duplicate month rejected; warning occurs only when deviation exceeds threshold | Implemented |
| FR-09 | BR-04; SRS-FR-08 | Share an assessment with an existing Installer and revoke access | Must | Installer views only shared cases; revocation removes access; Installer cannot edit | Implemented |
| FR-10 | BR-05; SRS-FR-10 | Administer Owner and Installer roles | Must | Admin-only server route changes only non-admin accounts between the two valid roles | Implemented |
| FR-11 | BR-06; SRS-FR-12 | Maintain components, rates, engineering parameters, and appliance references in the UI | Must for production | Admin can create, edit, deactivate, and audit reference rows | Not implemented; placeholder routes only |
| FR-12 | BR-09; SRS-FR-11 | Show a public landing page and role-specific dashboard | Should | Visitor sees landing; signed-in role receives corresponding dashboard | Implemented |
| FR-13 | BR-03; SRS-FR-15 | Generate a printable recommendation report | Must | Print-ready report contains assessment, recommended setup, sizing results, total cost, monthly savings, and payback | Not implemented; no dedicated report or print/export workflow |

## 4.2 Requirements traceability matrix

Every Must requirement has at least one planned test case. Source identifiers already present in code (`BR-08`, `BRULE-02`, `SRS-FR-04`, `SRS-FR-06`, `SRS-FR-07`, `SRS-FR-09`, `SRS-NFR-01`, and `SRS-NFR-02`) are retained for traceability. Other identifiers are assigned for this as-built report.

| BR or SR ID | FR ID | Test case ID | Verification level | Current result |
| --- | --- | --- | --- | --- |
| BR-01; SRS-FR-01 | FR-01 | TC-09 | System | Not Run |
| BR-01; SRS-FR-02 | FR-02 | TC-11 | System | Not Run |
| BR-01; SRS-FR-03 | FR-03 | TC-01, TC-11 | Unit and system | Not Run |
| BR-02; SRS-FR-06 | FR-04 | TC-02, TC-03, TC-04 | Unit and system | Not Run |
| BR-02; SRS-FR-14 | FR-04 | TC-08, TC-13 | Unit and system | Not Run |
| BR-02; SRS-FR-04 | FR-05 | TC-14 | System | Not Run |
| BR-02; SRS-FR-06 | FR-05 | TC-04 | Unit | Not Run |
| BR-03; BR-08; BRULE-02; SRS-FR-09 | FR-06 | TC-06, TC-07, TC-14, TC-20 | Unit and system | Not Run; monthly savings are not shown |
| BR-03; SRS-FR-15 | FR-13 | TC-20 | System | Not Run; dedicated report/print flow not implemented |
| BR-07; SRS-FR-07 | FR-07 | TC-13 | System | Not Run |
| BR-07; SRS-FR-13 | FR-07 | TC-11, TC-13 | System | Not Run |
| BR-01; SRS-FR-05 | FR-08 | TC-05, TC-12 | Unit and system | Not Run |
| BR-04; SRS-FR-08 | FR-09 | TC-10, TC-18 | System and security | Not Run |
| BR-05; SRS-FR-10 | FR-10 | TC-15, TC-18 | System and security | Not Run |
| BR-06; SRS-FR-12 | FR-11 | TC-16 | System | Not Run; feature gap confirmed in source |
| BR-09; SRS-FR-11 | FR-12 | TC-19 | System | Not Run |
| SRS-NFR-01 | FR-04 | TC-17 | Unit performance | Not Run |
| SRS-NFR-02 | FR-04, FR-06 | TC-02, TC-04, TC-05, TC-06, TC-07 | Unit | Not Run |

## 4.3 Test case design

All actual-result fields are intentionally marked Not Run. Execute the test before changing a row to Pass or Fail, record tester/date, and file a defect ID when applicable.

| Test case and objective | Requirement IDs and type | Preconditions and test data | Steps | Expected result and execution status |
| --- | --- | --- | --- | --- |
| **TC-01 Load validation**. Reject an empty or incomplete load profile. | SRS-FR-03, SRS-FR-14; negative/boundary; unit | One assessment with zero appliances; second profile with one appliance missing watts or hours; boundary hours 0 and 24, invalid hours below 0 or above 24 | 1. Call `ValidateLoads` for each profile. 2. Submit a sizing request with each invalid profile. | Empty profile and missing required values return named validation errors; hours 0 and 24 are accepted and out-of-range hours are rejected. Actual: Not Run. |
| **TC-02 Load and array arithmetic**. Verify energy, peak, and panel rounding calculations. | SRS-FR-06, SRS-NFR-02; positive/boundary; unit | Use known appliances and fixed `SizingParameters`; include exact and fractional panel-count boundaries | 1. Calculate daily Wh, night Wh, and peak W. 2. Calculate array Wp. 3. Divide by panel rating and size panel count. | Outputs match the documented formulas; whole panel count rounds up without adding a panel for a floating-point artifact. Actual: Not Run. Existing test methods cover each calculation. |
| **TC-03 Applicable configurations**. Check grid and no-grid branches. | BR-02, SRS-FR-06; positive/negative; unit | Same complete appliance profile; run once with grid and once without | 1. Request applicable configurations for a connected place. 2. Repeat with no connection. 3. Ask for hybrid with zero backup hours and with no essential appliance. | Connected place exposes grid-tied, hybrid, and off-grid candidates; no-grid has off-grid only; hybrid returns its not-applicable reason for either disqualifying condition. Actual: Not Run. |
| **TC-04 Component sizing and warnings**. Verify battery strings, component selection, and inverter fit. | SRS-FR-06; boundary/error; unit | Fixed catalog with multiple panels, batteries, and configuration-specific inverters; include a preferred panel and an undersized inverter catalog | 1. Size each applicable setup. 2. Repeat with preferred panel/battery IDs. 3. Remove a sufficiently rated inverter. | Counts are whole units/strings; preferred items are used when valid; auto-choice selects lowest lifetime cost under tie rules; absent sufficient inverter emits warning. Actual: Not Run. |
| **TC-05 Bill deviation**. Check warning threshold behavior. | SRS-FR-05, SRS-NFR-02; boundary; unit | Bill for a 30-day month; profile monthly consumption at exactly the threshold and just above it | 1. Call `CompareWithBill` for both profiles. 2. Repeat using a February month to confirm month length. | Monthly kWh uses calendar days; exactly-threshold deviation is not over threshold; greater deviation warns. Actual: Not Run. |
| **TC-06 Financial projection and payback**. Verify generation, rates, costs, replacements, and payback. | BR-03, BRULE-02, SRS-FR-09, SRS-NFR-02; positive; unit | Use flat parameters from test fixtures, then seeded sample parameters; one grid-tied request with known equipment costs | 1. Project all years. 2. Inspect year-one and later generation/rates. 3. Inspect maintenance and replacement year. 4. Confirm first year cumulative position > 0. | Values match hand calculations; replacement costs occur after expected life; payback is first year cumulative position becomes positive; sample test case expects year 3 under its fixed inputs. Actual: Not Run. |
| **TC-07 Recommendation and battery justification**. Check decision rules. | BR-03, BR-08, SRS-FR-09; branching; unit | Prepare summaries where hybrid payback is faster, equal, later, or absent; include brownout frequencies and no-grid case | 1. Call battery-justification method. 2. Call `Recommend` for each case. | No-grid recommends off-grid; frequent brownouts choose hybrid when financially justified; otherwise earliest payback wins; when none pays back, lowest cost wins. Actual: Not Run. |
| **TC-08 Missing parameter or utility rate**. Confirm failed run reports missing prerequisites. | SRS-FR-14; negative; service/system | Database test fixture with one missing required parameter; second case with grid connection but no effective utility rate | 1. Run sizing for each case. 2. Read returned errors and database result rows. | Service returns an actionable missing-key or missing-rate error and does not report a successful saved sizing. Actual: Not Run. Existing unit tests verify missing-parameter key reporting; database integration case is not present. |
| **TC-09 Registration**. Verify Owner self-registration. | SRS-FR-01; positive/negative; system | Clean test account email and a duplicate-email attempt | 1. Register valid details. 2. Confirm account role and login. 3. Attempt the same email again. | First registration creates an Owner account and can sign in with default confirmation setting; duplicate email is rejected. Actual: Not Run. |
| **TC-10 Share and revoke access**. Verify Installer read scope. | BR-04, SRS-FR-08; positive/negative; system | Owner account, Installer account, unrelated Installer, and two assessments | 1. Owner shares one assessment to Installer A. 2. Installer A opens it and another unshared case. 3. Owner unshares. 4. Installer A retries. 5. Installer attempts a write. | Shared case is visible; unshared and unrelated cases return no data; write is refused; revocation removes prior access. Actual: Not Run. |
| **TC-11 Assessment and appliance lifecycle**. Check Owner CRUD and outdated status. | SRS-FR-02, SRS-FR-03, SRS-FR-13; positive/negative; system | Owner with computed assessment, another Owner, valid appliance, and invalid quantity/hours | 1. Create assessment. 2. Add, edit, and remove appliance. 3. Attempt another user's ID. 4. Edit a sizing-relevant assessment setting. | Owner operations persist; invalid fields are rejected; unrelated user cannot access the case; previously computed result becomes Outdated after sizing input change. Actual: Not Run. |
| **TC-12 Bill entry constraints**. Reject future and duplicate billing months. | SRS-FR-05; negative/boundary; system | Owned assessment; current date; valid and duplicate month; future month; nonpositive kWh | 1. Add a valid bill. 2. Add another bill for same month. 3. Add future month. 4. Submit zero/negative kWh. | First record saves; duplicate month, future month, and invalid kWh are refused; valid bill comparison is advisory and does not block sizing. Actual: Not Run. |
| **TC-13 Persist snapshot and recompute**. Check result context and stale lifecycle. | BR-07, SRS-FR-07, SRS-FR-13, SRS-FR-14; positive; system | Complete assessment and valid reference rows; then edit appliance or sizing setting; update a reference value separately | 1. Compute. 2. Inspect stored result snapshot and projections. 3. Change appliance and inspect status. 4. Recompute. 5. Change a reference rate without changing assessment and inspect status. | Result records parameter snapshot, rate, time, and projections; appliance/input change flags Outdated; new run replaces prior results; reference-data changes do not automatically invalidate old results, so user must rerun. Actual: Not Run. |
| **TC-14 Result display and setup choice**. Verify result/comparison and choice validation. | SRS-FR-04, SRS-FR-06, SRS-FR-07, SRS-FR-09; positive/negative; system | Computed assessment with at least two saved setups and a shared Installer view | 1. Open results and compare. 2. Owner chooses a saved setup. 3. Post an unsized configuration. 4. Installer attempts to choose. | Results show assumptions, warnings, load and equipment; comparison shows finance and recommendation; Owner's saved choice persists; unsized choice is rejected; Installer cannot mutate. Actual: Not Run. |
| **TC-15 Administrator role change**. Check role restrictions and cookie refresh. | SRS-FR-10; positive/negative; security/system | Administrator, Owner, Installer, second Administrator, and signed-in Owner cookie | 1. Administrator switches Owner to Installer. 2. Wait for security-stamp validation interval and retry Owner route. 3. Try to modify Administrator and submit invalid role. 4. Non-admin posts role change directly. | Valid change succeeds; old role stops authorizing after stamp refresh; admin target is refused; invalid role is Bad Request; non-admin cannot access endpoint. Actual: Not Run. |
| **TC-16 Administrator reference-data routes**. Confirm current implementation status. | BR-06, SRS-FR-12; system/gap verification | Administrator and Owner accounts | 1. Open each of `/admin/components`, `/admin/rates`, `/admin/parameters`, and `/admin/appliances` as Administrator. 2. Repeat as Owner. | Administrator sees Phase 7 placeholders; Owner is refused. No CRUD operation is available. Record as known acceptance gap, not a passed maintenance feature. Actual: Not Run. |
| **TC-17 Sizing performance target**. Check legacy in-process performance criterion. | SRS-NFR-01; performance/unit | Use deterministic 50-appliance fixture on test host | 1. Run `Size_FiftyAppliancesFinishesWellUnderThreeSeconds`. 2. Record host/runtime and elapsed time. | Unit calculation completes under 3 seconds in the test process. Does not establish web/database latency. Actual: Not Run. Existing test method is present. |
| **TC-18 Authorization and anti-forgery**. Exercise direct routes and state-changing posts. | BR-04, BR-05; SRS-FR-08, SRS-FR-10; security/system | Visitor, Owner, Installer, Administrator; valid route IDs; invalid or missing anti-forgery token | 1. Request protected routes while signed out and as each role. 2. Submit write POSTs without valid token. 3. Attempt an Owner assessment mutation using another user's ID. | Authentication and role restrictions apply on server; missing/invalid token is rejected; ownership checks prevent cross-owner writes. Actual: Not Run. |
| **TC-19 Landing and dashboard**. Verify visitor and role-specific home page. | SRS-FR-11; system | Visitor, Owner with cases, Installer with shared case, Administrator with reference data | 1. Open `/` while signed out. 2. Open as each role. 3. Compare visible counts and navigation. | Visitor receives landing page; signed-in user receives dashboard for role; Owner/Installer counts reflect accessible assessments; Administrator sees account/reference counts. Actual: Not Run. |
| **TC-20 Monthly savings and printable report**. Verify the proposal's financial summary and report output. | BR-03; SRS-FR-09, SRS-FR-15; system/gap verification | Completed assessment with saved sizing, yearly projections, total cost, and recommendation | 1. Review the comparison for a monthly savings figure. 2. Locate a recommendation report action. 3. If present, open print preview and verify the assessment, recommended setup, sizing, cost, savings, and payback. | Acceptance requires a monthly savings amount and a print-ready recommendation report. Source review found annual projections and a comparison view but no dedicated monthly figure or print/export flow. Actual: Not Run; known gap. |

## 4.4 Test case inventory

| TC ID | Scenario and linked requirement | Test data summary | Expected result summary | Execution status |
| --- | --- | --- | --- | --- |
| TC-01 | Load validation; SRS-FR-03, 14 | Empty, incomplete, and boundary-hour appliance profiles | Errors for incomplete/out-of-range inputs | Not Run |
| TC-02 | Load and array math; SRS-FR-06, NFR-02 | Known appliance watts, quantities, hours, and parameters | Formula outputs and rounded counts match expectations | Not Run |
| TC-03 | Applicable configurations; BR-02 | Grid and no-grid assessments, hybrid edge cases | Correct topology list and applicability reason | Not Run |
| TC-04 | Component selection; SRS-FR-06 | Fixed catalog with preferred and undersized items | Counts and warnings are correct | Not Run |
| TC-05 | Bill threshold; SRS-FR-05 | Monthly consumption at and above threshold | Warning only above threshold | Not Run |
| TC-06 | Financial projection; BRULE-02 | Fixed costs, rates, generation, and lifetimes | Projected values and payback match hand calculations | Not Run |
| TC-07 | Recommendation; BR-08 | Payback comparisons and brownout answers | Correct setup and explanation selected | Not Run |
| TC-08 | Missing prerequisites; SRS-FR-14 | Missing parameter and missing rate cases | Actionable error; no successful result claimed | Not Run |
| TC-09 | Registration; SRS-FR-01 | New and duplicate email | New Owner account; duplicate rejected | Not Run |
| TC-10 | Share/revoke; SRS-FR-08 | Owner, shared/unshared Installer cases | Read access only while share exists | Not Run |
| TC-11 | CRUD/status; SRS-FR-02, 03, 13 | Owned and foreign IDs, computed result, valid/invalid rows | Owner-only changes and stale result status | Not Run |
| TC-12 | Bill constraints; SRS-FR-05 | Duplicate/future month, kWh boundaries | Invalid records rejected | Not Run |
| TC-13 | Snapshot/recompute; SRS-FR-07, 13 | Current and changed parameters/appliances | Snapshot retained, relevant changes flagged, rerun replaces results | Not Run |
| TC-14 | Results and choice; SRS-FR-04, 06, 07, 09 | Computed setups and invalid choice | Correct comparison and Owner-only saved choice | Not Run |
| TC-15 | Admin roles; SRS-FR-10 | Role switch, admin target, invalid role | Valid role change only; refresh revokes stale claims | Not Run |
| TC-16 | Planned reference pages; SRS-FR-12 | Admin and Owner accounts | Placeholder behavior recorded as known gap | Not Run |
| TC-17 | In-process performance; SRS-NFR-01 | 50 appliance entries | Under 3 seconds in unit-test process | Not Run |
| TC-18 | Authorization/anti-forgery; SRS-FR-08, 10 | Direct routes and invalid tokens | Protected operation rejected | Not Run |
| TC-19 | Landing/dashboard; SRS-FR-11 | Visitor and each signed-in role | Role-specific page and counts | Not Run |
| TC-20 | Monthly savings/report; BR-03, SRS-FR-09, 15 | Sized assessment and comparison | Monthly savings and printable recommendation report | Not Run; known gap |

## 4.5 Test execution summary

| Test run date | Total cases in this design | Passed | Failed | Blocked or not run | Defect IDs or notes |
| --- | ---: | ---: | ---: | ---: | --- |
| Not run for this documentation report | 20 | 0 | 0 | 20 | Execution evidence not supplied. The repository contains 66 unit-test methods, but no test run was performed for this report. |

# 5 Development and Deployment Reference

The test cases in this report are not executed. Run `dotnet test SolarFit.slnx` from the repository root to execute the existing unit suite for sizing, financial calculations, configuration applicability, bill warnings, and recommendations. It does not provide end-to-end verification of authentication, authorization, persistence, or browser workflows; record the run date, environment, result counts, and defects after execution.

## 5.1 Technology and repository map

| Area | Implementation |
| --- | --- |
| Web framework | ASP.NET Core MVC and Razor Pages, `net10.0` |
| Authentication | ASP.NET Core Identity with `ApplicationUser` and roles |
| Persistence | Entity Framework Core with SQL Server provider |
| Calculation services | `SizingService`, `FinancialService`, and `SizingRunService` |
| UI assets | Razor views, Bootstrap, jQuery validation, `site.css`, and app JavaScript |
| Database lifecycle | EF migrations, `SolarFitContext`, `DbInitializer`, and `SeedData` |
| Unit tests | xUnit in `SolarFit.Tests`, 37 sizing and 29 financial facts |

```text
SolarFit/Controllers/       MVC actions, routes, and access checks
SolarFit/Areas/Identity/    Registration, login, and account pages
SolarFit/Services/          Sizing, finance, data loading, access, and email file sender
SolarFit/Models/            Database entities, roles, and domain enums
SolarFit/Data/              Context, initializers, seed records, and migrations
SolarFit/ViewModels/        Controller-to-view contracts and validation
SolarFit/Views/             Server-rendered Razor views
SolarFit/wwwroot/           CSS, JavaScript, and static assets
SolarFit.Tests/             Sizing and financial service unit tests
docs/                       Project documentation
```

## 5.2 Local setup

Requirements: .NET 10 SDK and SQL Server. The default development connection uses SQL Server LocalDB on Windows.

From the repository root in PowerShell:

```powershell
dotnet tool restore
dotnet user-secrets set "SeedAdmin:Password" "Use-A-Strong-Local-Password" --project SolarFit/SolarFit.csproj
dotnet run --project SolarFit/SolarFit.csproj --launch-profile https
```

Open `https://localhost:7157`. If required, trust the local certificate once with `dotnet dev-certs https --trust`.

At startup in every environment, the initializer seeds missing system parameters, seeds each other reference table only when that table is empty, and ensures roles exist. When `SeedAdmin:Email` and `SeedAdmin:Password` are configured, it creates the configured Administrator if absent. The sample email in `appsettings.json` is `admin@solarfit.local`; a password is not checked into source. Pending migrations run automatically only in Development.

## 5.3 Configuration and deployment

ASP.NET Core configuration can be supplied by JSON files, user secrets in development, or environment variables. Example PowerShell settings:

```powershell
$env:ConnectionStrings__SolarFitConnection = "Server=localhost;Database=SolarFitDb;Trusted_Connection=True;TrustServerCertificate=True"
$env:SeedAdmin__Email = "admin@example.com"
$env:SeedAdmin__Password = "Read-From-A-Deployment-Secret-Store"
```

Use a production SQL Server connection and secret store for deployment. Apply migrations before starting an environment other than Development:

```powershell
dotnet tool restore
dotnet ef database update --project SolarFit/SolarFit.csproj --startup-project SolarFit/SolarFit.csproj
```

`DevFolderEmailSender` is currently registered in every environment. Identity confirmation and password-reset mail is written as HTML under `SolarFit/App_Data/dev-emails`; it is not sent externally. Account confirmation defaults to disabled. Replace the sender before enabling mail-dependent account flows in deployment.

## 5.4 Route inventory

URLs are generated in lowercase. Mutating endpoints use POST and are role-checked and anti-forgery protected as implemented in the controller.

| Method | Route | Access | Purpose |
| --- | --- | --- | --- |
| GET | `/` | Public/authenticated | Landing page or role dashboard |
| GET | `/about` | Public | Scope and preliminary-estimate disclosure |
| GET | `/identity/account/register` | Public | Register an Owner account |
| GET/POST | `/identity/account/login` | Public | Sign in |
| GET | `/assessments` | Owner or Installer | List owned or shared assessments; supports name search |
| GET | `/assessments/create` | Owner | Show new assessment form |
| POST | `/assessments/create` | Owner | Create assessment |
| GET | `/assessments/details/{id}` | Owner or shared Installer | View assessment, appliance, bills, and shares according to role |
| GET/POST | `/assessments/edit/{id}` | Owner | Edit grid/utility/brownout inputs |
| GET/POST | `/assessments/delete/{id}` | Owner | Confirm and delete owned assessment |
| POST | `/assessments/{assessmentId}/appliances/add` | Owner | Add appliance row |
| POST | `/assessments/{assessmentId}/appliances/edit/{id}` | Owner | Edit appliance row |
| POST | `/assessments/{assessmentId}/appliances/remove/{id}` | Owner | Remove appliance row |
| POST | `/assessments/share/{id}` and `/assessments/unshare/{id}/{shareId}` | Owner | Grant or revoke Installer read access |
| POST | `/assessments/bills/{id}` and `/assessments/bills/{id}/remove/{billId}` | Owner | Add or remove optional bill |
| POST | `/sizing/compute/{assessmentId}` | Owner | Compute or recompute sizing |
| GET | `/sizing/result/{assessmentId}` | Owner or shared Installer | View stored sizing result |
| POST | `/sizing/components/{assessmentId}` | Owner | Save preferred panel/battery and rerun sizing |
| GET | `/sizing/compare/{assessmentId}` | Owner or shared Installer | Compare financial projections and recommendation |
| POST | `/sizing/choose/{assessmentId}` | Owner | Store one configuration that has a result |
| GET | `/admin/users` | Administrator | View users and roles |
| POST | `/admin/users/{id}/role` | Administrator | Switch a non-admin account between Owner and Installer |
| GET | `/admin/components`, `/admin/rates`, `/admin/parameters`, `/admin/appliances` | Administrator | Phase 7 placeholder pages; no catalog CRUD |
| GET | `/error` | Public pipeline endpoint | Production exception page |

## 5.5 Parameter and reference-data ownership

The initializer inserts missing system parameter keys on startup so a newly introduced parameter can reach an existing database. Appliances, components, and utility rates are seeded only if the corresponding table is empty. Once rows exist, the initializer does not replace them. Seed descriptions mark values as samples. Because the administrator pages are placeholders, maintain production data through a controlled, reviewed database process until a UI workflow exists. Keep dates and source citations with values outside the application as part of that process.

# 6 Glossary and Source Inventory

## 6.1 Glossary

| Term | Meaning in SolarFit |
| --- | --- |
| Wh | Watt-hour, a unit of energy equal to one watt used for one hour |
| kWh | Kilowatt-hour, 1,000 Wh; the energy unit displayed on electricity bills |
| Wp | Watt-peak, nominal panel output rating |
| Grid-tied | PV configuration connected to utility; modeled daytime solar offsets home use and surplus is exported |
| Hybrid | Grid-connected PV with battery storage modeled for night use and brownout backup |
| Off-grid | PV and battery configuration without utility export; modeled generation serves load up to the full profile |
| Essential appliance | Appliance marked to remain powered during a brownout for hybrid backup sizing |
| System parameter | Engineering or financial value read from the database when sizing runs |
| Parameter snapshot | JSON copy of parameter values, units, and descriptions associated with a saved sizing result |
| Payback year | First projection year when cumulative position is positive; otherwise not reached during modeled life |
| Outdated assessment | Assessment whose sizing-relevant input changed after its stored result was computed |

## 6.2 Source inventory used for this report

| Source | Documentation use |
| --- | --- |
| `SolarFit/Program.cs` | Dependency registration, request pipeline, culture, and startup initializer behavior |
| `SolarFit/Controllers/` | Routes, roles, assessment workflows, and result navigation |
| `SolarFit/Services/SizingService.cs` | Load, panel, battery, inverter, applicability, and bill-comparison formulas |
| `SolarFit/Services/FinancialService.cs` | Generation, energy split, costs, payback, and recommendation behavior |
| `SolarFit/Services/SizingRunService.cs` | Database inputs, run validation, snapshots, and persistence |
| `SolarFit/Data/DbInitializer.cs` and `SeedData.cs` | Startup seeding, roles, sample values, and configured Administrator creation |
| `SolarFit/Models/` and `SolarFit/Data/SolarFitContext.cs` | Entity fields, relationships, and deletion behavior |
| `SolarFit.Tests/SizingServiceTests.cs` and `FinancialServiceTests.cs` | Existing unit-test inventory and testable calculations |
| `ELDNET Project Submission Template.docx.pdf` | Required BRD, SRS, FRS, traceability, test-design, and execution-summary structure |
