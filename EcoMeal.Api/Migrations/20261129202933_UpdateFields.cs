using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoMeal.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AvailableQuantitity",
                table: "Packages",
                newName: "AvailableQuantity");

            migrationBuilder.RenameColumn(
                name: "Quantitiy",
                table: "OrderPackages",
                newName: "Quantity");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AvailableQuantity",
                table: "Packages",
                newName: "AvailableQuantitity");

            migrationBuilder.RenameColumn(
                name: "Quantity",
                table: "OrderPackages",
                newName: "Quantitiy");
        }
    }
}
