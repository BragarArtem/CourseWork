using Microsoft.EntityFrameworkCore;
[Index(nameof(OrderID), nameof(IngredientID), IsUnique = true)]
public class ItemQuantity
{
    public int ID {get; set;}
    public int OrderID {get; set;}
    public Order Order {get; set;} = null!;
    public int IngredientID {get; set;}
    public Ingredient Ingredient {get; set;} = null!;
    public int Quantity{get; set;}
    public decimal? UnitPrice{get;set;}
}