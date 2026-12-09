using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrackUp.Api_.Migrations
{
    /// <inheritdoc />
    public partial class hackthontable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "owner_id",
                table: "teams",
                type: "text",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "HackathonsId",
                table: "teams",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Hackathons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistrationDeadline = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RegistrationStatus = table.Column<string>(type: "text", nullable: false),
                    ImageId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    DeliveryMethod = table.Column<string>(type: "text", nullable: false),
                    Giveaway = table.Column<string>(type: "text", nullable: false),
                    RegistrationUrl = table.Column<string>(type: "text", nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TeamSize = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hackathons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HackathonITFields",
                columns: table => new
                {
                    HackathonsId = table.Column<Guid>(type: "uuid", nullable: false),
                    ITFieldsId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HackathonITFields", x => new { x.HackathonsId, x.ITFieldsId });
                    table.ForeignKey(
                        name: "FK_HackathonITFields_Hackathons_HackathonsId",
                        column: x => x.HackathonsId,
                        principalTable: "Hackathons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HackathonITFields_it_fields_ITFieldsId",
                        column: x => x.ITFieldsId,
                        principalTable: "it_fields",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HackathonTranslations",
                columns: table => new
                {
                    HackathonId = table.Column<Guid>(type: "uuid", nullable: false),
                    LanguageCode = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Organizer = table.Column<string>(type: "text", nullable: true),
                    Location = table.Column<string>(type: "text", nullable: true),
                    Prizes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HackathonTranslations", x => new { x.HackathonId, x.LanguageCode });
                    table.ForeignKey(
                        name: "FK_HackathonTranslations_Hackathons_HackathonId",
                        column: x => x.HackathonId,
                        principalTable: "Hackathons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_teams_HackathonsId",
                table: "teams",
                column: "HackathonsId");

            migrationBuilder.CreateIndex(
                name: "IX_HackathonITFields_ITFieldsId",
                table: "HackathonITFields",
                column: "ITFieldsId");

            migrationBuilder.AddForeignKey(
                name: "FK_teams_Hackathons_HackathonsId",
                table: "teams",
                column: "HackathonsId",
                principalTable: "Hackathons",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_teams_Hackathons_HackathonsId",
                table: "teams");

            migrationBuilder.DropTable(
                name: "HackathonITFields");

            migrationBuilder.DropTable(
                name: "HackathonTranslations");

            migrationBuilder.DropTable(
                name: "Hackathons");

            migrationBuilder.DropIndex(
                name: "IX_teams_HackathonsId",
                table: "teams");

            migrationBuilder.DropColumn(
                name: "HackathonsId",
                table: "teams");

            migrationBuilder.AlterColumn<Guid>(
                name: "owner_id",
                table: "teams",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");
        }
    }
}
