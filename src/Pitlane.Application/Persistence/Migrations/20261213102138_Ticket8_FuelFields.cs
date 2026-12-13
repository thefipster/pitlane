using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pitlane.Application.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Ticket8_FuelFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsFullTank",
                table: "Entries",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Quantity",
                table: "Entries",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsFullTank",
                table: "Entries");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "Entries");
        }
    }
}
