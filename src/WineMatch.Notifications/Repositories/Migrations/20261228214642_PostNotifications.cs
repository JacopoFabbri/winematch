using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Notifications.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class PostNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "GroupKey",
                schema: "notifications",
                table: "notifications",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AddColumn<Guid>(
                name: "PostId",
                schema: "notifications",
                table: "notifications",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_notifications_PostId",
                schema: "notifications",
                table: "notifications",
                column: "PostId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_notifications_PostId",
                schema: "notifications",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "PostId",
                schema: "notifications",
                table: "notifications");

            migrationBuilder.AlterColumn<string>(
                name: "GroupKey",
                schema: "notifications",
                table: "notifications",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256);
        }
    }
}
