using Microsoft.EntityFrameworkCore;

[Index(nameof(Email), IsUnique = true)]
public class Customer
{
    public int ID {get; set;}
    public string Name {get;set;} = null!;
    public string? Phone {get;set;}
    public string? Email {get;set;}
    public string? City {get; set;}
    public string? Street {get; set;}
    public string? Building {get; set;}
    public List<Order>? Orders {get; set;} = new();
}
public class Order
{
    public int ID {get; set;}
    public int CustomerID {get; set;}
    public Customer Customer {get; set;} = null!;
    public DateTimeOffset CreatedAt {get;set;}
    public string Status {get; set;} = null!; 
}
[Index(nameof(Name), IsUnique = true)]
public class Unit
{
    public int ID {get; set;}
    public string Name {get; set;} = null!;
}
[Index(nameof(Name), IsUnique = true)]
public class Category
{
    public int ID {get; set;}
    public string Name {get; set;} = null!;
}
public class Ingredient
{
    public int ID {get; set;}
    public string Name {get; set;} = null!;
    public decimal Price {get; set;}
    public decimal PackSize {get; set;}
    public int CategoryID {get; set;}
    public Category Category {get; set;} = null!;
    public int UnitID {get; set;}
    public Unit Unit {get; set;} = null!;
    public DateTimeOffset DeletedAt {get; set;}
}
public class Recipe
{
    public int ID {get; set;}
    public string Name {get; set;} = null!;
    public string Description {get; set;} = null!;
}
[Index(nameof(OrderID), nameof(IngredientID), IsUnique = true)]
public class ItemQuantity
{
    public int ID {get; set;}
    public int OrderID {get; set;}
    public int IngredientID {get; set;}
    public int Quantity{get; set;}
}
[Index(nameof(RecipeID), nameof(IngredientID), IsUnique = true)]
public class RecipeItemQuantity
{
    public int ID {get; set;}
    public int RecipeID {get; set;}
    public int IngredientID {get; set;}
    public int Quantity{get; set;}
}
[Index(nameof(RecipeID), nameof(TasteID), IsUnique = true)]
public class RecipeTaste
{
    public int ID {get; set;}
    public int RecipeID {get; set;}
    public int TasteID {get; set;}
}