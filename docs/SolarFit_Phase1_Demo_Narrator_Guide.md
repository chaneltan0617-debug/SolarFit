# SolarFit Phase 1 Demo — Narrator's Guide

## Brief and goal

The instructor's class message asks teams to prepare a Phase 1 project demo for Wednesday next week, with more details to follow. It names CRUD as the minimum requirement. The message sets the demo focus; it does not change the application's feature scope.

This guide plans a 5–7 minute walkthrough. Adjust the timing when the instructor posts the final format. The core demonstration completes Create, Read, Update, and Delete for an assessment and an appliance entry in the Owner workflow.

## Opening narration

> Good morning. Our project is **SolarFit: A Web-Based Solar Power System Sizing and Savings Estimation System**. It lets households record appliance power ratings and daily use, estimates energy consumption and peak demand, and recommends solar panel, battery, and inverter capacity. Today I will demonstrate Create, Read, Update, and Delete using an assessment and its appliance records, which covers the CRUD minimum in the class announcement.

## Before the demo

- Use a development machine with the .NET 10 SDK and SQL Server LocalDB available.
- From the repository root, start SolarFit with `dotnet run --project SolarFit/SolarFit.csproj --launch-profile https` and open `https://localhost:7157`.
- Register and sign in as a demo Owner before presenting. Self-registration assigns the Owner role. Do not depend on an Administrator password; none is stored in source.
- Confirm that the Owner can open **My assessments**, create a draft, add an appliance, edit it, remove it, and delete the draft assessment.
- Use only fictional demo data. Delete only the temporary assessment made for this walkthrough.
- Development startup applies pending migrations and seeds sample reference values. Treat those values as illustrative, not as a real solar quote.

### Suggested demo data

| Field | Example |
| --- | --- |
| Assessment name | `Phase 1 CRUD Demo` |
| Grid connection | Connected |
| Utility | Meralco |
| Brownouts | Sometimes |
| Appliance | Fan |
| Power | 75 W (illustrative) |
| Quantity | 1 |
| Hours per day | 6 |
| Use period | Mostly daytime |

The reference picker is optional and may fill typical watts. For the demo, state that the example values are only test inputs.

## Live walkthrough

| Approx. time | Screen action | Narration |
| --- | --- | --- |
| 0:00–0:30 | Start on the Owner dashboard or **My assessments** list. | “SolarFit records a place's electricity setup and appliances. I’m using a temporary Owner account so the demo data stays separate.” |
| 0:30–1:20 | Select **New assessment**. Enter `Phase 1 CRUD Demo`, keep the grid connection enabled, choose Meralco and **Sometimes**, then save. | “Create: the Owner enters the place and grid details. SolarFit saves the assessment as a draft and opens its detail page.” |
| 1:20–1:50 | On the details page, point to the assessment name, grid information, status, and the empty Appliances table. | “Read: the saved assessment is visible in its detail view. The list and details are scoped to the signed-in Owner.” |
| 1:50–2:40 | Add the Fan using the suggested values. Click **Add appliance** and point to the new row. | “Create: I’m adding one appliance with its power, quantity, daily hours, and use period. The row appears in the assessment without a full page reload.” |
| 2:40–3:00 | Point to the Fan row in the table. | “Read: the table shows the stored appliance values and any essential or motor flags.” |
| 3:00–3:50 | Click **Edit** on the Fan row. Change hours from 6 to 7 and save. Then select **Edit details**, rename the assessment to `Phase 1 CRUD Demo — Updated`, and save. | “Update: I can edit an appliance inline and change the assessment details. SolarFit saves both changes. If an assessment already had sizing results, a sizing input change marks those results as needing recomputation.” |
| 3:50–4:30 | Click **Remove** for the Fan and accept the confirmation. | “Delete: removing the appliance asks for confirmation, then removes the row from this assessment.” |
| 4:30–5:30 | Select **Delete** for the temporary assessment. Read the confirmation warning, select **Confirm Delete**, and verify that the assessment is gone from the list. | “The Owner can also delete an assessment. The confirmation explains that dependent appliances, bills, results, and shares are removed with it. I’m deleting only this temporary demo record.” |
| 5:30–6:00 | Return to the list or dashboard and close. | “That completes CRUD for the assessment and appliance records. Owner changes are role-protected; Installers can only view assessments explicitly shared with them.” |

## If the instructor wants a shorter demo

Prioritize the assessment cycle: create it, open the details, edit the name, then delete the temporary record after showing the confirmation. If time remains, add and edit an appliance row before the delete step. Explicitly name each operation—Create, Read, Update, Delete—so the CRUD evidence is easy to follow.

## Scope notes for questions

- The demonstrated CRUD is Owner CRUD for assessments and appliance entries. Administrator component, rate, parameter, and appliance-reference maintenance pages are placeholders; do not present them as working CRUD.
- Solar sizing and comparison are available after the assessment has a complete appliance profile. The current comparison shows yearly savings projections; the approved project description's monthly savings figure and dedicated printable recommendation report are not present in the current UI.
- Seeded prices, rates, and engineering parameters are sample data. Do not describe a demo result as a quote or a site-validated design.
- Assessment and appliance changes are protected by Owner access checks. An Installer sees a case only while the Owner's share exists and cannot edit it.

## Backup plan

- If the app is already open, use the prepared demo Owner account and skip registration.
- If the utility dropdown has no usable option, enable **We have no electricity connection** and continue with assessment CRUD; no utility or brownout answer is then required.
- If the appliance row does not update after saving, pause, reload the assessment details, and check whether the change persisted before continuing.
- If the final demo time is shorter than expected, complete one full assessment CRUD cycle and describe appliance-row CRUD briefly rather than rushing through the sizing flow.
