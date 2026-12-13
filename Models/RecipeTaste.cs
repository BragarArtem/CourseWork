using Microsoft.EntityFrameworkCore;
[Index(nameof(RecipeID), nameof(TasteID), IsUnique = true)]
public class RecipeTaste
{
    public int ID {get; set;}
    public int RecipeID {get; set;}
    public Recipe Recipe {get; set;} = null!;
    public int TasteID {get; set;}
    public Taste Taste {get; set;} = null!;
}