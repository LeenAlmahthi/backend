using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrackUp.Api_.Migrations
{
    /// <inheritdoc />
    public partial class AddHackathonImageMediaRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Hackathons_ImageId",
                table: "Hackathons",
                column: "ImageId");

            migrationBuilder.AddForeignKey(
                name: "FK_Hackathons_media_files_ImageId",
                table: "Hackathons",
                column: "ImageId",
                principalTable: "media_files",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Hackathons_media_files_ImageId",
                table: "Hackathons");

            migrationBuilder.DropIndex(
                name: "IX_Hackathons_ImageId",
                table: "Hackathons");
        }
    }
}
