using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SolarFit.Data.Migrations
{
    /// <inheritdoc />
    public partial class PlainLanguageAssessment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "UtilityName",
                table: "Assessments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "ConfigurationType",
                table: "Assessments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<string>(
                name: "BrownoutFrequency",
                table: "Assessments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            // Existing assessments were all created with an electricity provider, so they start
            // as grid-connected (EF would otherwise fill the new column with false).
            migrationBuilder.AddColumn<bool>(
                name: "HasGridConnection",
                table: "Assessments",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BrownoutFrequency",
                table: "Assessments");

            migrationBuilder.DropColumn(
                name: "HasGridConnection",
                table: "Assessments");

            migrationBuilder.AlterColumn<string>(
                name: "UtilityName",
                table: "Assessments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ConfigurationType",
                table: "Assessments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);
        }
    }
}
