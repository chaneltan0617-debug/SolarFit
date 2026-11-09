using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SolarFit.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSolarFitDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApplianceReferences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TypicalWatts = table.Column<double>(type: "float", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsMotorLoad = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplianceReferences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Details = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Components",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Brand = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    RatingValue = table.Column<double>(type: "float", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ExpectedLifeYears = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Chemistry = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    NominalVoltage = table.Column<double>(type: "float", nullable: true),
                    SupportedConfiguration = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Components", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ElectricityRates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UtilityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RetailRatePerKwh = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ExportCreditPerKwh = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    EffectiveDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElectricityRates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SystemParameters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Key = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemParameters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Assessments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConfigurationType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BackupHours = table.Column<double>(type: "float", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UtilityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SelectedPanelId = table.Column<int>(type: "int", nullable: true),
                    SelectedBatteryId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Assessments_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Assessments_Components_SelectedBatteryId",
                        column: x => x.SelectedBatteryId,
                        principalTable: "Components",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assessments_Components_SelectedPanelId",
                        column: x => x.SelectedPanelId,
                        principalTable: "Components",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PriceHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ComponentId = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    EffectiveDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PriceHistory_Components_ComponentId",
                        column: x => x.ComponentId,
                        principalTable: "Components",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ApplianceEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssessmentId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Watts = table.Column<double>(type: "float", nullable: true),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    HoursPerDay = table.Column<double>(type: "float", nullable: true),
                    UsagePeriod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsCritical = table.Column<bool>(type: "bit", nullable: false),
                    IsMotorLoad = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplianceEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplianceEntries_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentShares",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssessmentId = table.Column<int>(type: "int", nullable: false),
                    InstallerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SharedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentShares", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentShares_AspNetUsers_InstallerId",
                        column: x => x.InstallerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AssessmentShares_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BillRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssessmentId = table.Column<int>(type: "int", nullable: false),
                    MonthYear = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KwhConsumed = table.Column<double>(type: "float", nullable: false),
                    AmountPaid = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BillRecords_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Quotations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssessmentId = table.Column<int>(type: "int", nullable: false),
                    InstallerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ConfigurationType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ArrayKwp = table.Column<double>(type: "float", nullable: false),
                    BatteryKwh = table.Column<double>(type: "float", nullable: true),
                    InverterKw = table.Column<double>(type: "float", nullable: false),
                    TotalPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AttachmentPath = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quotations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Quotations_AspNetUsers_InstallerId",
                        column: x => x.InstallerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Quotations_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SizingResults",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssessmentId = table.Column<int>(type: "int", nullable: false),
                    ConfigurationType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DailyEnergyWh = table.Column<double>(type: "float", nullable: false),
                    PeakDemandW = table.Column<double>(type: "float", nullable: false),
                    NightEnergyWh = table.Column<double>(type: "float", nullable: false),
                    ArrayWp = table.Column<double>(type: "float", nullable: false),
                    PanelCount = table.Column<int>(type: "int", nullable: false),
                    BatteryWh = table.Column<double>(type: "float", nullable: false),
                    BatteryAh = table.Column<double>(type: "float", nullable: false),
                    InverterW = table.Column<double>(type: "float", nullable: false),
                    PanelComponentId = table.Column<int>(type: "int", nullable: true),
                    BatteryComponentId = table.Column<int>(type: "int", nullable: true),
                    BatteryCount = table.Column<int>(type: "int", nullable: false),
                    InverterComponentId = table.Column<int>(type: "int", nullable: true),
                    ComputedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ParametersSnapshot = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SizingResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SizingResults_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SizingResults_Components_BatteryComponentId",
                        column: x => x.BatteryComponentId,
                        principalTable: "Components",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SizingResults_Components_InverterComponentId",
                        column: x => x.InverterComponentId,
                        principalTable: "Components",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SizingResults_Components_PanelComponentId",
                        column: x => x.PanelComponentId,
                        principalTable: "Components",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinancialProjections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SizingResultId = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    GenerationKwh = table.Column<double>(type: "float", nullable: false),
                    Savings = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Costs = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CumulativePosition = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinancialProjections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FinancialProjections_SizingResults_SizingResultId",
                        column: x => x.SizingResultId,
                        principalTable: "SizingResults",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplianceEntries_AssessmentId",
                table: "ApplianceEntries",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Assessments_SelectedBatteryId",
                table: "Assessments",
                column: "SelectedBatteryId");

            migrationBuilder.CreateIndex(
                name: "IX_Assessments_SelectedPanelId",
                table: "Assessments",
                column: "SelectedPanelId");

            migrationBuilder.CreateIndex(
                name: "IX_Assessments_UserId",
                table: "Assessments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentShares_AssessmentId_InstallerId",
                table: "AssessmentShares",
                columns: new[] { "AssessmentId", "InstallerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentShares_InstallerId",
                table: "AssessmentShares",
                column: "InstallerId");

            migrationBuilder.CreateIndex(
                name: "IX_BillRecords_AssessmentId_MonthYear",
                table: "BillRecords",
                columns: new[] { "AssessmentId", "MonthYear" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinancialProjections_SizingResultId",
                table: "FinancialProjections",
                column: "SizingResultId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceHistory_ComponentId",
                table: "PriceHistory",
                column: "ComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_AssessmentId",
                table: "Quotations",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_InstallerId",
                table: "Quotations",
                column: "InstallerId");

            migrationBuilder.CreateIndex(
                name: "IX_SizingResults_AssessmentId",
                table: "SizingResults",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_SizingResults_BatteryComponentId",
                table: "SizingResults",
                column: "BatteryComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_SizingResults_InverterComponentId",
                table: "SizingResults",
                column: "InverterComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_SizingResults_PanelComponentId",
                table: "SizingResults",
                column: "PanelComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_SystemParameters_Key",
                table: "SystemParameters",
                column: "Key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplianceEntries");

            migrationBuilder.DropTable(
                name: "ApplianceReferences");

            migrationBuilder.DropTable(
                name: "AssessmentShares");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "BillRecords");

            migrationBuilder.DropTable(
                name: "ElectricityRates");

            migrationBuilder.DropTable(
                name: "FinancialProjections");

            migrationBuilder.DropTable(
                name: "PriceHistory");

            migrationBuilder.DropTable(
                name: "Quotations");

            migrationBuilder.DropTable(
                name: "SystemParameters");

            migrationBuilder.DropTable(
                name: "SizingResults");

            migrationBuilder.DropTable(
                name: "Assessments");

            migrationBuilder.DropTable(
                name: "Components");
        }
    }
}
