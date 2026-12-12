-- Run this from the SQL console for the SolarFit database.
-- Before the app starts, expect seven migrations and empty application tables.
-- After the first startup on a fresh database, check the starter rows below.
SET NOCOUNT ON;

SELECT DB_NAME() AS DatabaseName;

SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;

SELECT 'Application roles' AS RecordType, COUNT(*) AS RecordCount FROM dbo.AspNetRoles
UNION ALL SELECT 'Administrators', COUNT(*)
    FROM dbo.AspNetUserRoles AS membership
    JOIN dbo.AspNetRoles AS role ON role.Id = membership.RoleId
    WHERE role.NormalizedName = N'ADMINISTRATOR'
UNION ALL SELECT 'Components', COUNT(*) FROM dbo.Components
UNION ALL SELECT 'Electricity rates', COUNT(*) FROM dbo.ElectricityRates
UNION ALL SELECT 'Appliance references', COUNT(*) FROM dbo.ApplianceReferences
UNION ALL SELECT 'Sizing assumptions', COUNT(*) FROM dbo.SystemParameters
UNION ALL SELECT 'Assessments', COUNT(*) FROM dbo.Assessments;
