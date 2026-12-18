using Microsoft.EntityFrameworkCore.Migrations;

namespace TrackUp.Api_.Migrations;

public partial class AddChatUnread : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Previous versions had tab-local markers. Start existing history as read.
        migrationBuilder.AddColumn<bool>(name: "IsRead", table: "Messages", type: "boolean",
            nullable: false, defaultValue: false);
        migrationBuilder.Sql("""UPDATE "Messages" SET "IsRead" = TRUE""");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "IsRead", table: "Messages");
}
