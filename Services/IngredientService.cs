using Microsoft.EntityFrameworkCore;

public class IngredientService
{
    private readonly CrustContext _db;

    public IngredientService(CrustContext db)
    {
        _db = db;
    }

    public Ingredient CreateIngredient(
    string name,
    decimal price,
    decimal packSize,
    string categoryName,
    string unitName)

    {

        var category = _db.Categories
        .FirstOrDefault(c => c.Name.ToLower() == categoryName.ToLower())
        ?? new Category { Name = categoryName };

        var unit = _db.Units
        .FirstOrDefault(u => u.Name.ToLower() == unitName.ToLower())
        ?? new Unit { Name = unitName };

        var ingredient = new Ingredient
        {
            Name = name,
            Price = price,
            PackSize = packSize,
            Category = category,
            Unit = unit
        };

        _db.Ingredients.Add(ingredient);
        _db.SaveChanges();

        return ingredient;
    }
}