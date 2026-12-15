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

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException(nameof(name), "Name of ingredient must not be empty.");
        }
        
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            throw new ValidationException(nameof(categoryName), "Category name must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(unitName))
        {
            throw new ValidationException(nameof(unitName), "Unit name must not be empty.");
        }

        if (price < 0 )
        {
            throw new ValidationException(nameof(price), "Price must not be lower than 0.");
        }

        if (packSize <= 0)
        {
            throw new ValidationException(nameof(packSize), "Pack size must be greater than 0.");
        }

    
        name = name.Trim();
        categoryName = categoryName.Trim();
        
        unitName = unitName.Trim();
        using var tx = _db.Database.BeginTransaction();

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
        try
        {
            _db.SaveChanges();
            tx.Commit();
        }

        catch (DbUpdateException ex)
        {
            throw DbExceptionMapper.Map(ex, nameof(Ingredient)); // DbExceptionMapper.Map - matching errors from Db
        }

        return ingredient;
    }
}