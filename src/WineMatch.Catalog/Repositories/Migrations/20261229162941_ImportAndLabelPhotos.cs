using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Catalog.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class ImportAndLabelPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DedupKey",
                schema: "catalog",
                table: "drinks",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                schema: "catalog",
                table: "drinks",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ImageAttempts",
                schema: "catalog",
                table: "drinks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ImageCredit",
                schema: "catalog",
                table: "drinks",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ImageId",
                schema: "catalog",
                table: "drinks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageLicense",
                schema: "catalog",
                table: "drinks",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImagePage",
                schema: "catalog",
                table: "drinks",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageSourceUrl",
                schema: "catalog",
                table: "drinks",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageState",
                schema: "catalog",
                table: "drinks",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "None"); // existing rows have no photo; the dedup key is filled at startup (seed service)

            migrationBuilder.CreateTable(
                name: "import_runs",
                schema: "catalog",
                columns: table => new
                {
                    Source = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Seen = table.Column<int>(type: "integer", nullable: false),
                    Inserted = table.Column<int>(type: "integer", nullable: false),
                    ErrorCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_runs", x => x.Source);
                });

            migrationBuilder.CreateIndex(
                name: "IX_drinks_Category_DedupKey",
                schema: "catalog",
                table: "drinks",
                columns: new[] { "Category", "DedupKey" });

            migrationBuilder.CreateIndex(
                name: "IX_drinks_ExternalId",
                schema: "catalog",
                table: "drinks",
                column: "ExternalId",
                unique: true,
                filter: "\"ExternalId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_drinks_ImageState_ImageAttempts_CreatedAt",
                schema: "catalog",
                table: "drinks",
                columns: new[] { "ImageState", "ImageAttempts", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "import_runs",
                schema: "catalog");

            migrationBuilder.DropIndex(
                name: "IX_drinks_Category_DedupKey",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropIndex(
                name: "IX_drinks_ExternalId",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropIndex(
                name: "IX_drinks_ImageState_ImageAttempts_CreatedAt",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "DedupKey",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "ImageAttempts",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "ImageCredit",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "ImageId",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "ImageLicense",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "ImagePage",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "ImageSourceUrl",
                schema: "catalog",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "ImageState",
                schema: "catalog",
                table: "drinks");
        }
    }
}
