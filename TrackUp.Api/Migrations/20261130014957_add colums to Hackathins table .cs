using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrackUp.Api_.Migrations
{
    /// <inheritdoc />
    public partial class addcolumstoHackathinstable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "Hackathons",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "Hackathons",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCancelled",
                table: "Hackathons",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPublished",
                table: "Hackathons",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "Hackathons");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "Hackathons");

            migrationBuilder.DropColumn(
                name: "IsCancelled",
                table: "Hackathons");

            migrationBuilder.DropColumn(
                name: "IsPublished",
                table: "Hackathons");
        }
    }
}
