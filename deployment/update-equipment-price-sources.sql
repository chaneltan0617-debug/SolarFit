-- Run against an existing SolarFit database before deploying the new app.
SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF NOT EXISTS (
    SELECT 1 FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112052007_AssessmentUpdatedAt'
)
    THROW 51000, 'Apply the earlier SolarFit migrations before this update.', 1;

IF NOT EXISTS (
    SELECT 1 FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211232828_AddEquipmentPriceSources'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [PriceSourcesSnapshot] nvarchar(max) NULL;
    ALTER TABLE [PriceHistory] ADD [QuoteDate] date NULL, [SourceReference] nvarchar(500) NULL, [SupplierName] nvarchar(120) NULL;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211232828_AddEquipmentPriceSources', N'10.0.14');
END;

COMMIT;
