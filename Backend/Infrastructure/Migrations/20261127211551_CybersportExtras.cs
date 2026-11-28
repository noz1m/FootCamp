using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CybersportExtras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TournamentMatches_TournamentId_Round_Position",
                table: "TournamentMatches");

            migrationBuilder.AddColumn<string>(
                name: "Bracket",
                table: "TournamentMatches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "winners");

            migrationBuilder.AddColumn<int>(
                name: "Player1Assists",
                table: "TournamentMatches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Player1Deaths",
                table: "TournamentMatches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Player1Kills",
                table: "TournamentMatches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Player2Assists",
                table: "TournamentMatches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Player2Deaths",
                table: "TournamentMatches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Player2Kills",
                table: "TournamentMatches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StreamUrl",
                table: "Matches",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MeetingMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MeetingMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MeetingMessages_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MeetingMessages_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlayerRatings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    GameName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Rating = table.Column<int>(type: "integer", nullable: false),
                    MatchesPlayed = table.Column<int>(type: "integer", nullable: false),
                    Wins = table.Column<int>(type: "integer", nullable: false),
                    Losses = table.Column<int>(type: "integer", nullable: false),
                    Draws = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerRatings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlayerRatings_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentMatches_TournamentId_Bracket_Round_Position",
                table: "TournamentMatches",
                columns: new[] { "TournamentId", "Bracket", "Round", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_MeetingMessages_MatchId_CreatedAt",
                table: "MeetingMessages",
                columns: new[] { "MatchId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MeetingMessages_UserId",
                table: "MeetingMessages",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerRatings_GameName_Rating",
                table: "PlayerRatings",
                columns: new[] { "GameName", "Rating" });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerRatings_UserId_GameName",
                table: "PlayerRatings",
                columns: new[] { "UserId", "GameName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MeetingMessages");

            migrationBuilder.DropTable(
                name: "PlayerRatings");

            migrationBuilder.DropIndex(
                name: "IX_TournamentMatches_TournamentId_Bracket_Round_Position",
                table: "TournamentMatches");

            migrationBuilder.DropColumn(
                name: "Bracket",
                table: "TournamentMatches");

            migrationBuilder.DropColumn(
                name: "Player1Assists",
                table: "TournamentMatches");

            migrationBuilder.DropColumn(
                name: "Player1Deaths",
                table: "TournamentMatches");

            migrationBuilder.DropColumn(
                name: "Player1Kills",
                table: "TournamentMatches");

            migrationBuilder.DropColumn(
                name: "Player2Assists",
                table: "TournamentMatches");

            migrationBuilder.DropColumn(
                name: "Player2Deaths",
                table: "TournamentMatches");

            migrationBuilder.DropColumn(
                name: "Player2Kills",
                table: "TournamentMatches");

            migrationBuilder.DropColumn(
                name: "StreamUrl",
                table: "Matches");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentMatches_TournamentId_Round_Position",
                table: "TournamentMatches",
                columns: new[] { "TournamentId", "Round", "Position" });
        }
    }
}
