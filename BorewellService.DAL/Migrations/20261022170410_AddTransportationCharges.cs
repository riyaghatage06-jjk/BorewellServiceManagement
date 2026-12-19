using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BorewellService.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddTransportationCharges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TransportRatePerKm",
                table: "Bookings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TransportationCharge",
                table: "Bookings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TravelDistanceKm",
                table: "Bookings",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TransportRatePerKm",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "TransportationCharge",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "TravelDistanceKm",
                table: "Bookings");
        }
    }
}
