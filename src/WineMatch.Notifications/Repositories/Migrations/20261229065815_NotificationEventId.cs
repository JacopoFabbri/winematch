using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Notifications.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class NotificationEventId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "EventId",
                schema: "notifications",
                table: "notifications",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_notifications_EventId",
                schema: "notifications",
                table: "notifications",
                column: "EventId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_notifications_EventId",
                schema: "notifications",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "EventId",
                schema: "notifications",
                table: "notifications");
        }
    }
}
