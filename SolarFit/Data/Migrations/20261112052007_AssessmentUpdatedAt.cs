using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SolarFit.Data.Migrations
{
    /// <inheritdoc />
    public partial class AssessmentUpdatedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Assessments",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
            // Existing assessments: treat their creation time as their last update.
            // Compile after the preceding ALTER TABLE when running the generated SQL script.
            migrationBuilder.Sql("EXEC(N'UPDATE [Assessments] SET [UpdatedAt] = [CreatedAt]');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Assessments");
        }
    }
}
