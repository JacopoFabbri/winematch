using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WineMatch.Events.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "events");

            migrationBuilder.CreateTable(
                name: "events",
                schema: "events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizerId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ActiveUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Visibility = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CityOsmId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CityName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    PlaceId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    PlaceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PlaceCity = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PlaceCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    PlaceLatitude = table.Column<double>(type: "double precision", nullable: true),
                    PlaceLongitude = table.Column<double>(type: "double precision", nullable: true),
                    AnswersEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    GuestListVisible = table.Column<bool>(type: "boolean", nullable: false),
                    GuestsCanInvite = table.Column<bool>(type: "boolean", nullable: false),
                    GroupChat = table.Column<bool>(type: "boolean", nullable: false),
                    SourceUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "event_comments",
                schema: "events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_comments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_event_comments_events_EventId",
                        column: x => x.EventId,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "event_invitations",
                schema: "events",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    InviteeId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    InviterId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Source = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_invitations", x => new { x.EventId, x.InviteeId });
                    table.ForeignKey(
                        name: "FK_event_invitations_events_EventId",
                        column: x => x.EventId,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "event_photos",
                schema: "events",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    PhotoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Width = table.Column<int>(type: "integer", nullable: false),
                    Height = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_photos", x => new { x.EventId, x.PhotoId });
                    table.ForeignKey(
                        name: "FK_event_photos_events_EventId",
                        column: x => x.EventId,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "event_responses",
                schema: "events",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Answer = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    AnsweredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_responses", x => new { x.EventId, x.UserId });
                    table.ForeignKey(
                        name: "FK_event_responses_events_EventId",
                        column: x => x.EventId,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pool_event_seen",
                schema: "events",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    SeenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pool_event_seen", x => new { x.UserId, x.EventId });
                    table.ForeignKey(
                        name: "FK_pool_event_seen_events_EventId",
                        column: x => x.EventId,
                        principalSchema: "events",
                        principalTable: "events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_event_comments_AuthorId",
                schema: "events",
                table: "event_comments",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_event_comments_EventId_CreatedAt",
                schema: "events",
                table: "event_comments",
                columns: new[] { "EventId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_event_invitations_InviteeId_CreatedAt",
                schema: "events",
                table: "event_invitations",
                columns: new[] { "InviteeId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_event_invitations_InviterId",
                schema: "events",
                table: "event_invitations",
                column: "InviterId");

            migrationBuilder.CreateIndex(
                name: "IX_event_responses_UserId",
                schema: "events",
                table: "event_responses",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_events_OrganizerId_StartsAt",
                schema: "events",
                table: "events",
                columns: new[] { "OrganizerId", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_events_Visibility_CountryCode_StartsAt_Id",
                schema: "events",
                table: "events",
                columns: new[] { "Visibility", "CountryCode", "StartsAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_pool_event_seen_EventId",
                schema: "events",
                table: "pool_event_seen",
                column: "EventId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "event_comments",
                schema: "events");

            migrationBuilder.DropTable(
                name: "event_invitations",
                schema: "events");

            migrationBuilder.DropTable(
                name: "event_photos",
                schema: "events");

            migrationBuilder.DropTable(
                name: "event_responses",
                schema: "events");

            migrationBuilder.DropTable(
                name: "pool_event_seen",
                schema: "events");

            migrationBuilder.DropTable(
                name: "events",
                schema: "events");
        }
    }
}
