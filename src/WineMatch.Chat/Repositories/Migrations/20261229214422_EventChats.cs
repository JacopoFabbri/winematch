using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Chat.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class EventChats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "DirectKey",
                schema: "chat",
                table: "conversations",
                type: "character varying(129)",
                maxLength: 129,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(129)",
                oldMaxLength: 129);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClosedAt",
                schema: "chat",
                table: "conversations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EventId",
                schema: "chat",
                table: "conversations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Title",
                schema: "chat",
                table: "conversations",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_conversations_EventId",
                schema: "chat",
                table: "conversations",
                column: "EventId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_conversations_EventId",
                schema: "chat",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                schema: "chat",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "EventId",
                schema: "chat",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "Title",
                schema: "chat",
                table: "conversations");

            migrationBuilder.AlterColumn<string>(
                name: "DirectKey",
                schema: "chat",
                table: "conversations",
                type: "character varying(129)",
                maxLength: 129,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(129)",
                oldMaxLength: 129,
                oldNullable: true);
        }
    }
}
