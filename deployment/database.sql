SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [Location] nvarchar(150) NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(128) NOT NULL,
        [ProviderKey] nvarchar(128) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(128) NOT NULL,
        [Name] nvarchar(128) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261108064545_InitialIdentity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261108064545_InitialIdentity', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [ApplianceReferences] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        [TypicalWatts] float NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [IsMotorLoad] bit NOT NULL,
        CONSTRAINT [PK_ApplianceReferences] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NULL,
        [Action] nvarchar(50) NOT NULL,
        [EntityName] nvarchar(100) NOT NULL,
        [EntityId] nvarchar(100) NULL,
        [Details] nvarchar(1000) NULL,
        [Timestamp] datetime2 NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [Components] (
        [Id] int NOT NULL IDENTITY,
        [Type] nvarchar(20) NOT NULL,
        [Brand] nvarchar(60) NOT NULL,
        [Model] nvarchar(80) NOT NULL,
        [RatingValue] float NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [ExpectedLifeYears] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Chemistry] nvarchar(20) NULL,
        [NominalVoltage] float NULL,
        [SupportedConfiguration] nvarchar(20) NULL,
        CONSTRAINT [PK_Components] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [ElectricityRates] (
        [Id] int NOT NULL IDENTITY,
        [UtilityName] nvarchar(100) NOT NULL,
        [RetailRatePerKwh] decimal(18,4) NOT NULL,
        [ExportCreditPerKwh] decimal(18,4) NOT NULL,
        [EffectiveDate] datetime2 NOT NULL,
        CONSTRAINT [PK_ElectricityRates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [SystemParameters] (
        [Id] int NOT NULL IDENTITY,
        [Key] nvarchar(50) NOT NULL,
        [Value] decimal(18,6) NOT NULL,
        [Unit] nvarchar(20) NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        CONSTRAINT [PK_SystemParameters] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [Assessments] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ConfigurationType] nvarchar(20) NOT NULL,
        [BackupHours] float NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [UtilityName] nvarchar(100) NOT NULL,
        [SelectedPanelId] int NULL,
        [SelectedBatteryId] int NULL,
        CONSTRAINT [PK_Assessments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Assessments_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Assessments_Components_SelectedBatteryId] FOREIGN KEY ([SelectedBatteryId]) REFERENCES [Components] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Assessments_Components_SelectedPanelId] FOREIGN KEY ([SelectedPanelId]) REFERENCES [Components] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [PriceHistory] (
        [Id] int NOT NULL IDENTITY,
        [ComponentId] int NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [EffectiveDate] datetime2 NOT NULL,
        CONSTRAINT [PK_PriceHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PriceHistory_Components_ComponentId] FOREIGN KEY ([ComponentId]) REFERENCES [Components] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [ApplianceEntries] (
        [Id] int NOT NULL IDENTITY,
        [AssessmentId] int NOT NULL,
        [Name] nvarchar(80) NOT NULL,
        [Watts] float NULL,
        [Quantity] int NOT NULL,
        [HoursPerDay] float NULL,
        [UsagePeriod] nvarchar(20) NOT NULL,
        [IsCritical] bit NOT NULL,
        [IsMotorLoad] bit NOT NULL,
        CONSTRAINT [PK_ApplianceEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ApplianceEntries_Assessments_AssessmentId] FOREIGN KEY ([AssessmentId]) REFERENCES [Assessments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [AssessmentShares] (
        [Id] int NOT NULL IDENTITY,
        [AssessmentId] int NOT NULL,
        [InstallerId] nvarchar(450) NOT NULL,
        [SharedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AssessmentShares] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AssessmentShares_AspNetUsers_InstallerId] FOREIGN KEY ([InstallerId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_AssessmentShares_Assessments_AssessmentId] FOREIGN KEY ([AssessmentId]) REFERENCES [Assessments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [BillRecords] (
        [Id] int NOT NULL IDENTITY,
        [AssessmentId] int NOT NULL,
        [MonthYear] datetime2 NOT NULL,
        [KwhConsumed] float NOT NULL,
        [AmountPaid] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_BillRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BillRecords_Assessments_AssessmentId] FOREIGN KEY ([AssessmentId]) REFERENCES [Assessments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [Quotations] (
        [Id] int NOT NULL IDENTITY,
        [AssessmentId] int NOT NULL,
        [InstallerId] nvarchar(450) NOT NULL,
        [ConfigurationType] nvarchar(20) NOT NULL,
        [ArrayKwp] float NOT NULL,
        [BatteryKwh] float NULL,
        [InverterKw] float NOT NULL,
        [TotalPrice] decimal(18,2) NOT NULL,
        [ValidUntil] datetime2 NULL,
        [Notes] nvarchar(1000) NULL,
        [AttachmentPath] nvarchar(260) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Quotations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Quotations_AspNetUsers_InstallerId] FOREIGN KEY ([InstallerId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Quotations_Assessments_AssessmentId] FOREIGN KEY ([AssessmentId]) REFERENCES [Assessments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [SizingResults] (
        [Id] int NOT NULL IDENTITY,
        [AssessmentId] int NOT NULL,
        [ConfigurationType] nvarchar(20) NOT NULL,
        [DailyEnergyWh] float NOT NULL,
        [PeakDemandW] float NOT NULL,
        [NightEnergyWh] float NOT NULL,
        [ArrayWp] float NOT NULL,
        [PanelCount] int NOT NULL,
        [BatteryWh] float NOT NULL,
        [BatteryAh] float NOT NULL,
        [InverterW] float NOT NULL,
        [PanelComponentId] int NULL,
        [BatteryComponentId] int NULL,
        [BatteryCount] int NOT NULL,
        [InverterComponentId] int NULL,
        [ComputedAt] datetime2 NOT NULL,
        [ParametersSnapshot] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_SizingResults] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SizingResults_Assessments_AssessmentId] FOREIGN KEY ([AssessmentId]) REFERENCES [Assessments] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SizingResults_Components_BatteryComponentId] FOREIGN KEY ([BatteryComponentId]) REFERENCES [Components] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SizingResults_Components_InverterComponentId] FOREIGN KEY ([InverterComponentId]) REFERENCES [Components] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SizingResults_Components_PanelComponentId] FOREIGN KEY ([PanelComponentId]) REFERENCES [Components] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE TABLE [FinancialProjections] (
        [Id] int NOT NULL IDENTITY,
        [SizingResultId] int NOT NULL,
        [Year] int NOT NULL,
        [GenerationKwh] float NOT NULL,
        [Savings] decimal(18,2) NOT NULL,
        [Costs] decimal(18,2) NOT NULL,
        [CumulativePosition] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_FinancialProjections] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FinancialProjections_SizingResults_SizingResultId] FOREIGN KEY ([SizingResultId]) REFERENCES [SizingResults] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_ApplianceEntries_AssessmentId] ON [ApplianceEntries] ([AssessmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_Assessments_SelectedBatteryId] ON [Assessments] ([SelectedBatteryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_Assessments_SelectedPanelId] ON [Assessments] ([SelectedPanelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_Assessments_UserId] ON [Assessments] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AssessmentShares_AssessmentId_InstallerId] ON [AssessmentShares] ([AssessmentId], [InstallerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_AssessmentShares_InstallerId] ON [AssessmentShares] ([InstallerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BillRecords_AssessmentId_MonthYear] ON [BillRecords] ([AssessmentId], [MonthYear]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_FinancialProjections_SizingResultId] ON [FinancialProjections] ([SizingResultId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_PriceHistory_ComponentId] ON [PriceHistory] ([ComponentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_Quotations_AssessmentId] ON [Quotations] ([AssessmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_Quotations_InstallerId] ON [Quotations] ([InstallerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_SizingResults_AssessmentId] ON [SizingResults] ([AssessmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_SizingResults_BatteryComponentId] ON [SizingResults] ([BatteryComponentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_SizingResults_InverterComponentId] ON [SizingResults] ([InverterComponentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE INDEX [IX_SizingResults_PanelComponentId] ON [SizingResults] ([PanelComponentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SystemParameters_Key] ON [SystemParameters] ([Key]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109095428_AddSolarFitDomain'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109095428_AddSolarFitDomain', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109143609_PlainLanguageAssessment'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Assessments]') AND [c].[name] = N'UtilityName');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Assessments] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Assessments] ALTER COLUMN [UtilityName] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109143609_PlainLanguageAssessment'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Assessments]') AND [c].[name] = N'ConfigurationType');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Assessments] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Assessments] ALTER COLUMN [ConfigurationType] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109143609_PlainLanguageAssessment'
)
BEGIN
    ALTER TABLE [Assessments] ADD [BrownoutFrequency] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109143609_PlainLanguageAssessment'
)
BEGIN
    ALTER TABLE [Assessments] ADD [HasGridConnection] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109143609_PlainLanguageAssessment'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109143609_PlainLanguageAssessment', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109150034_SizingResultDetails'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [BackupHours] float NOT NULL DEFAULT 0.0E0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109150034_SizingResultDetails'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [DepthOfDischarge] float NOT NULL DEFAULT 0.0E0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109150034_SizingResultDetails'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [EssentialLoadW] float NOT NULL DEFAULT 0.0E0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109150034_SizingResultDetails'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [InstalledArrayWp] float NOT NULL DEFAULT 0.0E0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109150034_SizingResultDetails'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [InstalledBatteryWh] float NOT NULL DEFAULT 0.0E0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109150034_SizingResultDetails'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [LargestMotorW] float NOT NULL DEFAULT 0.0E0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109150034_SizingResultDetails'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [Warnings] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109150034_SizingResultDetails'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109150034_SizingResultDetails', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [EquipmentCost] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [ExportCreditPerKwh] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [FirstYearExportedKwh] float NOT NULL DEFAULT 0.0E0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [FirstYearGenerationKwh] float NOT NULL DEFAULT 0.0E0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [FirstYearSavings] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [FirstYearSelfConsumedKwh] float NOT NULL DEFAULT 0.0E0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [HasSavings] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [InstallationCost] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [PaybackYear] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [RateUtilityName] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [RetailRatePerKwh] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    ALTER TABLE [SizingResults] ADD [TotalCost] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109151549_FinancialSummary'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109151549_FinancialSummary', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112052007_AssessmentUpdatedAt'
)
BEGIN
    ALTER TABLE [Assessments] ADD [UpdatedAt] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112052007_AssessmentUpdatedAt'
)
BEGIN
    EXEC(N'UPDATE [Assessments] SET [UpdatedAt] = [CreatedAt]');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112052007_AssessmentUpdatedAt'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112052007_AssessmentUpdatedAt', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;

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
GO
