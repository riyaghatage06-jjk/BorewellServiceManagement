using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BorewellService.DAL.Migrations
{
    /// <inheritdoc />
    public partial class RemoveWhatsAppFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WhatsAppCustomerLinks");

            migrationBuilder.DropTable(
                name: "WhatsAppLinkVerifications");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WhatsAppCustomerLinks",
                columns: table => new
                {
                    WhatsAppCustomerLinkId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false),
                    WhatsAppNumber = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WhatsAppCustomerLinks", x => x.WhatsAppCustomerLinkId);
                    table.ForeignKey(
                        name: "FK_WhatsAppCustomerLinks_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WhatsAppLinkVerifications",
                columns: table => new
                {
                    WhatsAppLinkVerificationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsUsed = table.Column<bool>(type: "bit", nullable: false),
                    VerificationCodeHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WhatsAppNumber = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WhatsAppLinkVerifications", x => x.WhatsAppLinkVerificationId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppCustomerLinks_CustomerId",
                table: "WhatsAppCustomerLinks",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppCustomerLinks_WhatsAppNumber",
                table: "WhatsAppCustomerLinks",
                column: "WhatsAppNumber",
                unique: true);
        }
    }
}
