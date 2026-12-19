using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BorewellService.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddLastCancelledByTechnician : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LastCancelledByTechnicianId",
                table: "Bookings",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastCancelledByTechnicianId",
                table: "Bookings");
        }
    }
}
