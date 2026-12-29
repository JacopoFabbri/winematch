using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Catalog.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class CorrectionsAndStoppedSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StoppedAt",
                schema: "catalog",
                table: "import_runs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImportedName",
                schema: "catalog",
                table: "drinks",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StoppedAt",
                schema: "catalog",
                table: "import_runs");

            migrationBuilder.DropColumn(
                name: "ImportedName",
                schema: "catalog",
                table: "drinks");
        }
    }
}
