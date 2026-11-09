using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SolarFit.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinancialSummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "EquipmentCost",
                table: "SizingResults",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ExportCreditPerKwh",
                table: "SizingResults",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "FirstYearExportedKwh",
                table: "SizingResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "FirstYearGenerationKwh",
                table: "SizingResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<decimal>(
                name: "FirstYearSavings",
                table: "SizingResults",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<double>(
                name: "FirstYearSelfConsumedKwh",
                table: "SizingResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<bool>(
                name: "HasSavings",
                table: "SizingResults",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "InstallationCost",
                table: "SizingResults",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "PaybackYear",
                table: "SizingResults",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RateUtilityName",
                table: "SizingResults",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RetailRatePerKwh",
                table: "SizingResults",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalCost",
                table: "SizingResults",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EquipmentCost",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "ExportCreditPerKwh",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "FirstYearExportedKwh",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "FirstYearGenerationKwh",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "FirstYearSavings",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "FirstYearSelfConsumedKwh",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "HasSavings",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "InstallationCost",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "PaybackYear",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "RateUtilityName",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "RetailRatePerKwh",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "TotalCost",
                table: "SizingResults");
        }
    }
}
