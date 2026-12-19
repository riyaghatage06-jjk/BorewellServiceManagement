using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BorewellService.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddBorewellBookingDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DrillingTechnique",
                table: "Bookings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PropertyType",
                table: "Bookings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PurposeOfBorewell",
                table: "Bookings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DrillingTechnique",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "PropertyType",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "PurposeOfBorewell",
                table: "Bookings");
        }
    }
}
