using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Profiles.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class InitialProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "profiles");

            migrationBuilder.CreateTable(
                name: "profiles",
                schema: "profiles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Gender = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    CityOsmId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CityName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CityRegion = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    CountryCode = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    Bio = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_profiles", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "taste_entries",
                schema: "profiles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DrinkId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AddedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_taste_entries", x => new { x.UserId, x.DrinkId });
                });

            migrationBuilder.CreateTable(
                name: "vintages",
                schema: "profiles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DrinkId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vintages", x => new { x.UserId, x.DrinkId, x.Year });
                    table.ForeignKey(
                        name: "FK_vintages_taste_entries_UserId_DrinkId",
                        columns: x => new { x.UserId, x.DrinkId },
                        principalSchema: "profiles",
                        principalTable: "taste_entries",
                        principalColumns: new[] { "UserId", "DrinkId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_profiles_BirthDate",
                schema: "profiles",
                table: "profiles",
                column: "BirthDate");

            migrationBuilder.CreateIndex(
                name: "IX_profiles_CountryCode_CityOsmId",
                schema: "profiles",
                table: "profiles",
                columns: new[] { "CountryCode", "CityOsmId" });

            migrationBuilder.CreateIndex(
                name: "IX_taste_entries_DrinkId",
                schema: "profiles",
                table: "taste_entries",
                column: "DrinkId");

            migrationBuilder.CreateIndex(
                name: "IX_taste_entries_UserId_Category_Position",
                schema: "profiles",
                table: "taste_entries",
                columns: new[] { "UserId", "Category", "Position" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "profiles",
                schema: "profiles");

            migrationBuilder.DropTable(
                name: "vintages",
                schema: "profiles");

            migrationBuilder.DropTable(
                name: "taste_entries",
                schema: "profiles");
        }
    }
}
