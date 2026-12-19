using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BorewellService.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationCustomerOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "Locations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Locations_CustomerId",
                table: "Locations",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Locations_Customers_CustomerId",
                table: "Locations",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "CustomerId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Locations_Customers_CustomerId",
                table: "Locations");

            migrationBuilder.DropIndex(
                name: "IX_Locations_CustomerId",
                table: "Locations");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "Locations");
        }
    }
}
