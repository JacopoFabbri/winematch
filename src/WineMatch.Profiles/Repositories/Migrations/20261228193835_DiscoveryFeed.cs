using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Profiles.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class DiscoveryFeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ChangedAt",
                schema: "profiles",
                table: "profiles",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            // Existing profiles: the last change known is the last save.
            migrationBuilder.Sql("UPDATE profiles.profiles SET \"ChangedAt\" = \"UpdatedAt\";");

            migrationBuilder.CreateIndex(
                name: "IX_profiles_ChangedAt_UserId",
                schema: "profiles",
                table: "profiles",
                columns: new[] { "ChangedAt", "UserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_profiles_ChangedAt_UserId",
                schema: "profiles",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "ChangedAt",
                schema: "profiles",
                table: "profiles");
        }
    }
}
