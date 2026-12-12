using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CriticalCrust.Migrations
{
    /// <inheritdoc />
    public partial class A3_RestrictIngredientDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ItemQuantities_Ingredients_IngredientID",
                table: "ItemQuantities");

            migrationBuilder.AddForeignKey(
                name: "FK_ItemQuantities_Ingredients_IngredientID",
                table: "ItemQuantities",
                column: "IngredientID",
                principalTable: "Ingredients",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ItemQuantities_Ingredients_IngredientID",
                table: "ItemQuantities");

            migrationBuilder.AddForeignKey(
                name: "FK_ItemQuantities_Ingredients_IngredientID",
                table: "ItemQuantities",
                column: "IngredientID",
                principalTable: "Ingredients",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
