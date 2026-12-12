using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CriticalCrust.Migrations
{
    /// <inheritdoc />
    public partial class A2_ItemQuantityUnitPrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "UnitPrice",
                table: "ItemQuantities",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnitPrice",
                table: "ItemQuantities");
        }
    }
}
