using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SolarFit.Data.Migrations
{
    /// <inheritdoc />
    public partial class SizingResultDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "BackupHours",
                table: "SizingResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "DepthOfDischarge",
                table: "SizingResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "EssentialLoadW",
                table: "SizingResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "InstalledArrayWp",
                table: "SizingResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "InstalledBatteryWh",
                table: "SizingResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "LargestMotorW",
                table: "SizingResults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "Warnings",
                table: "SizingResults",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BackupHours",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "DepthOfDischarge",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "EssentialLoadW",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "InstalledArrayWp",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "InstalledBatteryWh",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "LargestMotorW",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "Warnings",
                table: "SizingResults");
        }
    }
}
