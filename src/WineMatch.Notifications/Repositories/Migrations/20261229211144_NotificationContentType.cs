using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Notifications.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class NotificationContentType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                schema: "notifications",
                table: "notifications",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContentType",
                schema: "notifications",
                table: "notifications");
        }
    }
}
