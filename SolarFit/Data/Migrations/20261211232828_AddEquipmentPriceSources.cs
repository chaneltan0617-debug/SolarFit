using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SolarFit.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEquipmentPriceSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PriceSourcesSnapshot",
                table: "SizingResults",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "QuoteDate",
                table: "PriceHistory",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceReference",
                table: "PriceHistory",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SupplierName",
                table: "PriceHistory",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceSourcesSnapshot",
                table: "SizingResults");

            migrationBuilder.DropColumn(
                name: "QuoteDate",
                table: "PriceHistory");

            migrationBuilder.DropColumn(
                name: "SourceReference",
                table: "PriceHistory");

            migrationBuilder.DropColumn(
                name: "SupplierName",
                table: "PriceHistory");
        }
    }
}
