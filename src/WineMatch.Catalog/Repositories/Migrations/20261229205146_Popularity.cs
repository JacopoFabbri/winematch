using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Catalog.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class Popularity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CardCount",
                schema: "catalog",
                table: "drinks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CardCountAt",
                schema: "catalog",
                table: "drinks",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExternalPopularity",
                schema: "catalog",
                table: "drinks",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Popularity",
                schema: "catalog",
                table: "drinks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PostCount",
                schema: "catalog",
                table: "drinks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PostCountAt",
                schema: "catalog",
                table: "drinks",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "processed_messages",
                schema: "catalog",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processed_messages", x => x.Key);
                });

            migrationBuilder.CreateIndex(
                name: "IX_drinks_Popularity_ExternalPopularity_Name",
                schema: "catalog",
                table: "drinks",
                columns: new[] { "Popularity", "ExternalPopularity", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_processed_messages_ProcessedAt",
                schema: "catalog",
                table: "processed_messages",
                column: "ProcessedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "processed_messages",
                schema: "catalog");

            migrationBuilder.DropIndex(
                name: "IX_drinks_Popularity_ExternalPopularity_Name",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "CardCount",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "CardCountAt",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "ExternalPopularity",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "Popularity",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "PostCount",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "PostCountAt",
                schema: "catalog",
                table: "drinks");
        }
    }
}
