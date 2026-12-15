susing Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CriticalCrust.Migrations
{
    /// <inheritdoc />
    public partial class B1_IngredientConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ingredients_CategoryID",
                table: "Ingredients");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_CategoryID",
                table: "Ingredients",
                column: "CategoryID",
                filter: "\"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_Name",
                table: "Ingredients",
                column: "Name",
                unique: true,
                filter: "\"DeletedAt\" IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ingredient_PackSize_Positive",
                table: "Ingredients",
                sql: "\"PackSize\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Ingredient_Price_NonNegative",
                table: "Ingredients",
                sql: "\"Price\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ingredients_CategoryID",
                table: "Ingredients");

            migrationBuilder.DropIndex(
                name: "IX_Ingredients_Name",
                table: "Ingredients");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ingredient_PackSize_Positive",
                table: "Ingredients");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Ingredient_Price_NonNegative",
                table: "Ingredients");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_CategoryID",
                table: "Ingredients",
                column: "CategoryID");
        }
    }
}
