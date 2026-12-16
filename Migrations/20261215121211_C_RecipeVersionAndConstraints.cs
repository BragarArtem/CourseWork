using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CriticalCrust.Migrations
{
    /// <inheritdoc />
    public partial class C_RecipeVersionAndConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RecipeItemQuantities_Ingredients_IngredientID",
                table: "RecipeItemQuantities");

            migrationBuilder.DropForeignKey(
                name: "FK_RecipeTastes_Tastes_TasteID",
                table: "RecipeTastes");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Recipes",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "Recipes",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddCheckConstraint(
                name: "CK_RecipeItemQuantities_Quantity_Positive",
                table: "RecipeItemQuantities",
                sql: "\"Quantity\" > 0");

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeItemQuantities_Ingredients_IngredientID",
                table: "RecipeItemQuantities",
                column: "IngredientID",
                principalTable: "Ingredients",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeTastes_Tastes_TasteID",
                table: "RecipeTastes",
                column: "TasteID",
                principalTable: "Tastes",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RecipeItemQuantities_Ingredients_IngredientID",
                table: "RecipeItemQuantities");

            migrationBuilder.DropForeignKey(
                name: "FK_RecipeTastes_Tastes_TasteID",
                table: "RecipeTastes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RecipeItemQuantities_Quantity_Positive",
                table: "RecipeItemQuantities");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Recipes");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Recipes",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeItemQuantities_Ingredients_IngredientID",
                table: "RecipeItemQuantities",
                column: "IngredientID",
                principalTable: "Ingredients",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeTastes_Tastes_TasteID",
                table: "RecipeTastes",
                column: "TasteID",
                principalTable: "Tastes",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
