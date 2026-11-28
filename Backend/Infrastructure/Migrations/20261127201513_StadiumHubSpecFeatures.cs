using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StadiumHubSpecFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bookings_StadiumId",
                table: "Bookings");

            migrationBuilder.AddColumn<int>(
                name: "DiscountPercentage",
                table: "Stadiums",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FreeCancellationHours",
                table: "Stadiums",
                type: "integer",
                nullable: false,
                defaultValue: 24);

            migrationBuilder.AddColumn<decimal>(
                name: "FullVenuePricePerHour",
                table: "Stadiums",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "Stadiums",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "ModerationComment",
                table: "Stadiums",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RefundPercentage",
                table: "Stadiums",
                type: "integer",
                nullable: false,
                defaultValue: 100);

            migrationBuilder.AddColumn<Guid>(
                name: "SportTypeId",
                table: "Stadiums",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VenueType",
                table: "Stadiums",
                type: "text",
                nullable: false,
                defaultValue: "stadium");

            migrationBuilder.AddColumn<int>(
                name: "AtmosphereRating",
                table: "Reviews",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OwnerRespondedAt",
                table: "Reviews",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OwnerResponse",
                table: "Reviews",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PcQualityRating",
                table: "Reviews",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvitedById",
                table: "MatchRequests",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "MatchRequests",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Team",
                table: "MatchRequests",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "MatchRequests",
                type: "text",
                nullable: false,
                defaultValue: "request");

            migrationBuilder.AddColumn<Guid>(
                name: "BookingId",
                table: "Matches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "GameId",
                table: "Matches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                table: "Matches",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "SkillLevel",
                table: "Matches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SportTypeId",
                table: "Matches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "Matches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TournamentFormat",
                table: "Matches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AmenitiesPrice",
                table: "Bookings",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "BookingType",
                table: "Bookings",
                type: "text",
                nullable: false,
                defaultValue: "full_venue");

            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "Bookings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "Bookings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RefundAmount",
                table: "Bookings",
                type: "numeric(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AvatarUrl",
                table: "AspNetUsers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RefreshToken",
                table: "AspNetUsers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RefreshTokenExpiryTime",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ComputerClubSpecs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StadiumId = table.Column<Guid>(type: "uuid", nullable: false),
                    TotalPCs = table.Column<int>(type: "integer", nullable: false),
                    VIPZoneAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    ConsoleZoneAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComputerClubSpecs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComputerClubSpecs_Stadiums_StadiumId",
                        column: x => x.StadiumId,
                        principalTable: "Stadiums",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Favorites",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "text", nullable: false),
                    StadiumId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Favorites", x => new { x.UserId, x.StadiumId });
                    table.ForeignKey(
                        name: "FK_Favorites_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Favorites_Stadiums_StadiumId",
                        column: x => x.StadiumId,
                        principalTable: "Stadiums",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: false),
                    IsRead = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NotificationSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<string>(type: "text", nullable: false),
                    IsEmailEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    IsInAppEnabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationSettings_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PCWorkstations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClubId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkstationNumber = table.Column<int>(type: "integer", nullable: false),
                    WorkstationType = table.Column<string>(type: "text", nullable: false),
                    Cpu = table.Column<string>(type: "text", nullable: true),
                    Gpu = table.Column<string>(type: "text", nullable: true),
                    RamGb = table.Column<int>(type: "integer", nullable: true),
                    MonitorSize = table.Column<double>(type: "double precision", nullable: true),
                    MonitorHz = table.Column<int>(type: "integer", nullable: true),
                    Peripherals = table.Column<string>(type: "text", nullable: true),
                    PricePerHour = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    PositionX = table.Column<int>(type: "integer", nullable: false),
                    PositionY = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PCWorkstations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PCWorkstations_Stadiums_ClubId",
                        column: x => x.ClubId,
                        principalTable: "Stadiums",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReporterId = table.Column<string>(type: "text", nullable: false),
                    EntityType = table.Column<string>(type: "text", nullable: false),
                    EntityId = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    AdminResponse = table.Column<string>(type: "text", nullable: true),
                    ResolvedById = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reports_AspNetUsers_ReporterId",
                        column: x => x.ReporterId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReviewPhotos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    PhotoUrl = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewPhotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReviewPhotos_Reviews_ReviewId",
                        column: x => x.ReviewId,
                        principalTable: "Reviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SportTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Icon = table.Column<string>(type: "text", nullable: true),
                    IsPhysical = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StadiumAmenities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StadiumId = table.Column<Guid>(type: "uuid", nullable: false),
                    AmenityType = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    AdditionalPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StadiumAmenities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StadiumAmenities_Stadiums_StadiumId",
                        column: x => x.StadiumId,
                        principalTable: "Stadiums",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StadiumSchedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StadiumId = table.Column<Guid>(type: "uuid", nullable: false),
                    DayOfWeek = table.Column<int>(type: "integer", nullable: false),
                    OpenTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    CloseTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StadiumSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StadiumSchedules_Stadiums_StadiumId",
                        column: x => x.StadiumId,
                        principalTable: "Stadiums",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupportedGames",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClubId = table.Column<Guid>(type: "uuid", nullable: false),
                    GameName = table.Column<string>(type: "text", nullable: false),
                    GameIcon = table.Column<string>(type: "text", nullable: true),
                    IsInstalled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportedGames", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupportedGames_Stadiums_ClubId",
                        column: x => x.ClubId,
                        principalTable: "Stadiums",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SystemLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: true),
                    Method = table.Column<string>(type: "text", nullable: false),
                    Path = table.Column<string>(type: "text", nullable: false),
                    StatusCode = table.Column<int>(type: "integer", nullable: false),
                    DurationMs = table.Column<long>(type: "bigint", nullable: false),
                    IpAddress = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tournaments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Format = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    WinnerId = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tournaments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Tournaments_AspNetUsers_WinnerId",
                        column: x => x.WinnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Tournaments_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BlockedTimes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StadiumId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkstationId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlockedTimes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BlockedTimes_PCWorkstations_WorkstationId",
                        column: x => x.WorkstationId,
                        principalTable: "PCWorkstations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BlockedTimes_Stadiums_StadiumId",
                        column: x => x.StadiumId,
                        principalTable: "Stadiums",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BookingPCs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkstationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PricePerHour = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingPCs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingPCs_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BookingPCs_PCWorkstations_WorkstationId",
                        column: x => x.WorkstationId,
                        principalTable: "PCWorkstations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BookingAmenities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    AmenityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingAmenities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingAmenities_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BookingAmenities_StadiumAmenities_AmenityId",
                        column: x => x.AmenityId,
                        principalTable: "StadiumAmenities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TournamentMatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Round = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Player1Id = table.Column<string>(type: "text", nullable: true),
                    Player2Id = table.Column<string>(type: "text", nullable: true),
                    Score1 = table.Column<int>(type: "integer", nullable: true),
                    Score2 = table.Column<int>(type: "integer", nullable: true),
                    WinnerId = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    PlayedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentMatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TournamentMatches_AspNetUsers_Player1Id",
                        column: x => x.Player1Id,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentMatches_AspNetUsers_Player2Id",
                        column: x => x.Player2Id,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentMatches_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Stadiums_IsActive_IsApproved",
                table: "Stadiums",
                columns: new[] { "IsActive", "IsApproved" });

            migrationBuilder.CreateIndex(
                name: "IX_Stadiums_SportTypeId",
                table: "Stadiums",
                column: "SportTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Stadiums_VenueType",
                table: "Stadiums",
                column: "VenueType");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_BookingId",
                table: "Matches",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_GameId",
                table: "Matches",
                column: "GameId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_IsPublic_Status",
                table: "Matches",
                columns: new[] { "IsPublic", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Matches_SportTypeId",
                table: "Matches",
                column: "SportTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_StadiumId_StartTime_EndTime",
                table: "Bookings",
                columns: new[] { "StadiumId", "StartTime", "EndTime" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Status",
                table: "Bookings",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_RefreshToken",
                table: "AspNetUsers",
                column: "RefreshToken");

            migrationBuilder.CreateIndex(
                name: "IX_BlockedTimes_StadiumId_StartTime_EndTime",
                table: "BlockedTimes",
                columns: new[] { "StadiumId", "StartTime", "EndTime" });

            migrationBuilder.CreateIndex(
                name: "IX_BlockedTimes_WorkstationId",
                table: "BlockedTimes",
                column: "WorkstationId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingAmenities_AmenityId",
                table: "BookingAmenities",
                column: "AmenityId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingAmenities_BookingId",
                table: "BookingAmenities",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingPCs_BookingId",
                table: "BookingPCs",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingPCs_WorkstationId",
                table: "BookingPCs",
                column: "WorkstationId");

            migrationBuilder.CreateIndex(
                name: "IX_ComputerClubSpecs_StadiumId",
                table: "ComputerClubSpecs",
                column: "StadiumId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Favorites_StadiumId",
                table: "Favorites",
                column: "StadiumId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead",
                table: "Notifications",
                columns: new[] { "UserId", "IsRead" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationSettings_UserId_Type",
                table: "NotificationSettings",
                columns: new[] { "UserId", "Type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PCWorkstations_ClubId_WorkstationNumber",
                table: "PCWorkstations",
                columns: new[] { "ClubId", "WorkstationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reports_EntityType_EntityId",
                table: "Reports",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_ReporterId",
                table: "Reports",
                column: "ReporterId");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_Status",
                table: "Reports",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewPhotos_ReviewId",
                table: "ReviewPhotos",
                column: "ReviewId");

            migrationBuilder.CreateIndex(
                name: "IX_SportTypes_Name",
                table: "SportTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StadiumAmenities_StadiumId",
                table: "StadiumAmenities",
                column: "StadiumId");

            migrationBuilder.CreateIndex(
                name: "IX_StadiumSchedules_StadiumId_DayOfWeek",
                table: "StadiumSchedules",
                columns: new[] { "StadiumId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_SupportedGames_ClubId_GameName",
                table: "SupportedGames",
                columns: new[] { "ClubId", "GameName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SystemLogs_CreatedAt",
                table: "SystemLogs",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentMatches_Player1Id",
                table: "TournamentMatches",
                column: "Player1Id");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentMatches_Player2Id",
                table: "TournamentMatches",
                column: "Player2Id");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentMatches_TournamentId_Round_Position",
                table: "TournamentMatches",
                columns: new[] { "TournamentId", "Round", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_Tournaments_MatchId",
                table: "Tournaments",
                column: "MatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Tournaments_WinnerId",
                table: "Tournaments",
                column: "WinnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Matches_Bookings_BookingId",
                table: "Matches",
                column: "BookingId",
                principalTable: "Bookings",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Matches_SportTypes_SportTypeId",
                table: "Matches",
                column: "SportTypeId",
                principalTable: "SportTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Matches_SupportedGames_GameId",
                table: "Matches",
                column: "GameId",
                principalTable: "SupportedGames",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Stadiums_SportTypes_SportTypeId",
                table: "Stadiums",
                column: "SportTypeId",
                principalTable: "SportTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Matches_Bookings_BookingId",
                table: "Matches");

            migrationBuilder.DropForeignKey(
                name: "FK_Matches_SportTypes_SportTypeId",
                table: "Matches");

            migrationBuilder.DropForeignKey(
                name: "FK_Matches_SupportedGames_GameId",
                table: "Matches");

            migrationBuilder.DropForeignKey(
                name: "FK_Stadiums_SportTypes_SportTypeId",
                table: "Stadiums");

            migrationBuilder.DropTable(
                name: "BlockedTimes");

            migrationBuilder.DropTable(
                name: "BookingAmenities");

            migrationBuilder.DropTable(
                name: "BookingPCs");

            migrationBuilder.DropTable(
                name: "ComputerClubSpecs");

            migrationBuilder.DropTable(
                name: "Favorites");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "NotificationSettings");

            migrationBuilder.DropTable(
                name: "Reports");

            migrationBuilder.DropTable(
                name: "ReviewPhotos");

            migrationBuilder.DropTable(
                name: "SportTypes");

            migrationBuilder.DropTable(
                name: "StadiumSchedules");

            migrationBuilder.DropTable(
                name: "SupportedGames");

            migrationBuilder.DropTable(
                name: "SystemLogs");

            migrationBuilder.DropTable(
                name: "TournamentMatches");

            migrationBuilder.DropTable(
                name: "StadiumAmenities");

            migrationBuilder.DropTable(
                name: "PCWorkstations");

            migrationBuilder.DropTable(
                name: "Tournaments");

            migrationBuilder.DropIndex(
                name: "IX_Stadiums_IsActive_IsApproved",
                table: "Stadiums");

            migrationBuilder.DropIndex(
                name: "IX_Stadiums_SportTypeId",
                table: "Stadiums");

            migrationBuilder.DropIndex(
                name: "IX_Stadiums_VenueType",
                table: "Stadiums");

            migrationBuilder.DropIndex(
                name: "IX_Matches_BookingId",
                table: "Matches");

            migrationBuilder.DropIndex(
                name: "IX_Matches_GameId",
                table: "Matches");

            migrationBuilder.DropIndex(
                name: "IX_Matches_IsPublic_Status",
                table: "Matches");

            migrationBuilder.DropIndex(
                name: "IX_Matches_SportTypeId",
                table: "Matches");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_StadiumId_StartTime_EndTime",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_Status",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_RefreshToken",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "DiscountPercentage",
                table: "Stadiums");

            migrationBuilder.DropColumn(
                name: "FreeCancellationHours",
                table: "Stadiums");

            migrationBuilder.DropColumn(
                name: "FullVenuePricePerHour",
                table: "Stadiums");

            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "Stadiums");

            migrationBuilder.DropColumn(
                name: "ModerationComment",
                table: "Stadiums");

            migrationBuilder.DropColumn(
                name: "RefundPercentage",
                table: "Stadiums");

            migrationBuilder.DropColumn(
                name: "SportTypeId",
                table: "Stadiums");

            migrationBuilder.DropColumn(
                name: "VenueType",
                table: "Stadiums");

            migrationBuilder.DropColumn(
                name: "AtmosphereRating",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "OwnerRespondedAt",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "OwnerResponse",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "PcQualityRating",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "InvitedById",
                table: "MatchRequests");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "MatchRequests");

            migrationBuilder.DropColumn(
                name: "Team",
                table: "MatchRequests");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "MatchRequests");

            migrationBuilder.DropColumn(
                name: "BookingId",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "GameId",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "IsPublic",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "SkillLevel",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "SportTypeId",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "Title",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "TournamentFormat",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "AmenitiesPrice",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "BookingType",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "RefundAmount",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "AvatarUrl",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "RefreshToken",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "RefreshTokenExpiryTime",
                table: "AspNetUsers");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_StadiumId",
                table: "Bookings",
                column: "StadiumId");
        }
    }
}
