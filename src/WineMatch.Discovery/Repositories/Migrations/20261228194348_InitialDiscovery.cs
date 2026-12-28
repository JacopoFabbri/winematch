using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Discovery.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class InitialDiscovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "discovery");

            migrationBuilder.CreateTable(
                name: "candidates",
                schema: "discovery",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CountryCode = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    CityOsmId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Gender = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    DrinkCount = table.Column<int>(type: "integer", nullable: false),
                    FeatureKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    FeatureWeights = table.Column<double[]>(type: "double precision[]", nullable: false),
                    ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidates", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "likes",
                schema: "discovery",
                columns: table => new
                {
                    FromUserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ToUserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_likes", x => new { x.FromUserId, x.ToUserId });
                });

            migrationBuilder.CreateTable(
                name: "pool_settings",
                schema: "discovery",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CountryCode = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: true),
                    CityOsmId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    CityName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    MinAge = table.Column<int>(type: "integer", nullable: false),
                    MaxAge = table.Column<int>(type: "integer", nullable: false),
                    Genders = table.Column<string[]>(type: "text[]", nullable: false),
                    SimilarPercent = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pool_settings", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "processed_messages",
                schema: "discovery",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processed_messages", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "seen_profiles",
                schema: "discovery",
                columns: table => new
                {
                    ViewerId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SeenUserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SeenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seen_profiles", x => new { x.ViewerId, x.SeenUserId });
                });

            migrationBuilder.CreateTable(
                name: "sync_cursors",
                schema: "discovery",
                columns: table => new
                {
                    Name = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sync_cursors", x => x.Name);
                });

            migrationBuilder.CreateIndex(
                name: "IX_candidates_ChangedAt",
                schema: "discovery",
                table: "candidates",
                column: "ChangedAt");

            migrationBuilder.CreateIndex(
                name: "IX_candidates_CountryCode_BirthDate",
                schema: "discovery",
                table: "candidates",
                columns: new[] { "CountryCode", "BirthDate" });

            migrationBuilder.CreateIndex(
                name: "IX_likes_ToUserId_CreatedAt",
                schema: "discovery",
                table: "likes",
                columns: new[] { "ToUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_processed_messages_ProcessedAt",
                schema: "discovery",
                table: "processed_messages",
                column: "ProcessedAt");

            migrationBuilder.CreateIndex(
                name: "IX_seen_profiles_SeenUserId",
                schema: "discovery",
                table: "seen_profiles",
                column: "SeenUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "candidates",
                schema: "discovery");

            migrationBuilder.DropTable(
                name: "likes",
                schema: "discovery");

            migrationBuilder.DropTable(
                name: "pool_settings",
                schema: "discovery");

            migrationBuilder.DropTable(
                name: "processed_messages",
                schema: "discovery");

            migrationBuilder.DropTable(
                name: "seen_profiles",
                schema: "discovery");

            migrationBuilder.DropTable(
                name: "sync_cursors",
                schema: "discovery");
        }
    }
}
