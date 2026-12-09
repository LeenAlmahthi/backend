using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrackUp.Api_.Migrations
{
    /// <inheritdoc />
    public partial class AddConnectionsAndChatReliability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Messages_SenderId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ReadAt",
                table: "Messages");

            migrationBuilder.AlterColumn<string>(
                name: "Content",
                table: "Messages",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(5000)",
                oldMaxLength: 5000);

            migrationBuilder.AddColumn<Guid>(
            name: "ClientMessageId",
            table: "Messages",
            type: "uuid",
            nullable: true);
            
            migrationBuilder.Sql("""
                UPDATE "Messages"
                SET "ClientMessageId" = gen_random_uuid()
                WHERE "ClientMessageId" IS NULL;
                """); migrationBuilder.Sql("""
                UPDATE "Messages"
                SET "ClientMessageId" = gen_random_uuid()
                WHERE "ClientMessageId" IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "ClientMessageId",
                table: "Messages",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "Connections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserLowId = table.Column<string>(type: "text", nullable: false),
                    UserHighId = table.Column<string>(type: "text", nullable: false),
                    RequestedBy = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    RequestCycleId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RespondedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Connections", x => x.Id);
                    table.CheckConstraint("CK_Connections_RequestedBy", "\"RequestedBy\" = \"UserLowId\" OR \"RequestedBy\" = \"UserHighId\"");
                    table.CheckConstraint("CK_Connections_Status", "\"Status\" IN ('pending', 'accepted', 'rejected', 'cancelled', 'disconnected')");
                    table.CheckConstraint("CK_Connections_UserPair", "\"UserLowId\" < \"UserHighId\"");
                    table.ForeignKey(
                        name: "FK_Connections_AspNetUsers_RequestedBy",
                        column: x => x.RequestedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Connections_AspNetUsers_UserHighId",
                        column: x => x.UserHighId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Connections_AspNetUsers_UserLowId",
                        column: x => x.UserLowId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Messages_SenderId_ClientMessageId",
                table: "Messages",
                columns: new[] { "SenderId", "ClientMessageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Connections_RequestCycleId",
                table: "Connections",
                column: "RequestCycleId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Connections_RequestedBy",
                table: "Connections",
                column: "RequestedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_UserHighId",
                table: "Connections",
                column: "UserHighId");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_UserLowId_UserHighId",
                table: "Connections",
                columns: new[] { "UserLowId", "UserHighId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Connections");

            migrationBuilder.DropIndex(
                name: "IX_Messages_SenderId_ClientMessageId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ClientMessageId",
                table: "Messages");

            migrationBuilder.AlterColumn<string>(
                name: "Content",
                table: "Messages",
                type: "character varying(5000)",
                maxLength: 5000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReadAt",
                table: "Messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_SenderId",
                table: "Messages",
                column: "SenderId");
        }
    }
}
