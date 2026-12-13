using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pitlane.Application.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Ticket11_FollowUps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FollowsEntryId",
                table: "Entries",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Entries_FollowsEntryId",
                table: "Entries",
                column: "FollowsEntryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Entries_Entries_FollowsEntryId",
                table: "Entries",
                column: "FollowsEntryId",
                principalTable: "Entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Entries_Entries_FollowsEntryId",
                table: "Entries");

            migrationBuilder.DropIndex(
                name: "IX_Entries_FollowsEntryId",
                table: "Entries");

            migrationBuilder.DropColumn(
                name: "FollowsEntryId",
                table: "Entries");
        }
    }
}
