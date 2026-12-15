using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CriticalCrust.Migrations
{
    /// <inheritdoc />
    public partial class A9_OrderStatusCheckAndIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_CustomerID",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CustomerID_CreatedAt",
                table: "Orders",
                columns: new[] { "CustomerID", "CreatedAt" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Order_Status",
                table: "Orders",
                sql: "\"Status\" IN ('Created','Processing','Paid','Shipped','Delivered','Rejected')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_CustomerID_CreatedAt",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Order_Status",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CustomerID",
                table: "Orders",
                column: "CustomerID");
        }
    }
}
