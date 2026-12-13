using Microsoft.EntityFrameworkCore;
[Index(nameof(RecipeID), nameof(IngredientID), IsUnique = true)]
public class RecipeItemQuantity
{
    public int ID {get; set;}
    public int RecipeID {get; set;}
    public Recipe Recipe {get; set;} = null!;
    public int IngredientID {get; set;}
    public Ingredient Ingredient {get; set;} = null!;
    public decimal Quantity{get; set;}
}