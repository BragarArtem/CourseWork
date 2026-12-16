using Microsoft.EntityFrameworkCore;
using Npgsql;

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

        if (price < 0)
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

        try
        {
            var category = GetOrCreateCategory(categoryName);
            var unit = GetOrCreateUnit(unitName);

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
            tx.Commit();

            return ingredient;
        }
        catch (DbUpdateException ex)
        {
            tx.Rollback();
            throw DbExceptionMapper.Map(ex, nameof(Ingredient));
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public (int OldID, int NewID) ReplaceIngredientUnit(int ingredientID, int newUnitID)
    {
        using var tx = _db.Database.BeginTransaction();

        try
        {
            var ingredient = _db.Ingredients
                .FromSql($"""
                    SELECT *
                    FROM "Ingredients"
                    WHERE "ID" = {ingredientID}
                    FOR UPDATE
                    """)
                .IgnoreQueryFilters()
                .AsEnumerable()
                .FirstOrDefault();
                

            if (ingredient == null)
            {
                throw new NotFoundException("Ingredient", "Ingredient not found.");
            }

            if (ingredient.DeletedAt != null)
            {
                throw new ConflictException("Ingredient", "Ingredient is already archived.");
            }

            if (ingredient.UnitID == newUnitID)
            {
                throw new ValidationException(nameof(newUnitID), "New unit must differ from current unit.");
            }

            var newUnitExists = _db.Units.Any(u => u.ID == newUnitID);
            if (!newUnitExists)
            {
                throw new NotFoundException("Unit", "Target unit not found.");
            }

            ingredient.DeletedAt = DateTimeOffset.UtcNow;

            var replacement = new Ingredient
            {
                Name = ingredient.Name,
                Price = ingredient.Price,
                PackSize = ingredient.PackSize,
                CategoryID = ingredient.CategoryID,
                UnitID = newUnitID
            };

            _db.Ingredients.Add(replacement);
            _db.SaveChanges();
            tx.Commit();

            return (ingredient.ID, replacement.ID);
        }
        catch (DbUpdateException ex)
        {
            tx.Rollback();
            throw DbExceptionMapper.Map(ex, nameof(Ingredient));
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private Category GetOrCreateCategory(string categoryName)
    {
        var existing = _db.Categories
            .FirstOrDefault(c => c.Name.ToLower() == categoryName.ToLower());

        if (existing != null)
        {
            return existing;
        }

        var newCategory = new Category { Name = categoryName };
        _db.Categories.Add(newCategory);

        try
        {
            _db.SaveChanges();
            return newCategory;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            _db.Entry(newCategory).State = EntityState.Detached;
            return _db.Categories
                .First(c => c.Name.ToLower() == categoryName.ToLower());
        }
    }

    private Unit GetOrCreateUnit(string unitName)
    {
        var existing = _db.Units
            .FirstOrDefault(u => u.Name.ToLower() == unitName.ToLower());

        if (existing != null)
        {
            return existing;
        }

        var newUnit = new Unit { Name = unitName };
        _db.Units.Add(newUnit);

        try
        {
            _db.SaveChanges();
            return newUnit;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            _db.Entry(newUnit).State = EntityState.Detached;
            return _db.Units
                .First(u => u.Name.ToLower() == unitName.ToLower());
        }
    }
    public void DeleteIngredient(int ingredientID)
    {
        using var tx = _db.Database.BeginTransaction();

        try
        {
            var ingredient = _db.Ingredients
                .FromSql($"""
                    SELECT *
                    FROM "Ingredients"
                    WHERE "ID" = {ingredientID}
                    FOR UPDATE
                    """)
                .IgnoreQueryFilters()
                .AsEnumerable()
                .FirstOrDefault();

            if (ingredient == null)
            {
                throw new NotFoundException("Ingredient", "Ingredient not found.");
            }

            if (ingredient.DeletedAt != null)
            {
                throw new ConflictException("Ingredient", "Ingredient is already deleted.");
            }

            ingredient.DeletedAt = DateTimeOffset.UtcNow;
            _db.SaveChanges();
            tx.Commit();
        }
        catch (DbUpdateException ex)
        {
            tx.Rollback();
            throw DbExceptionMapper.Map(ex, nameof(Ingredient));
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
    public List<Ingredient> GetIngredientsByCategory(int categoryID, int page, int pageSize)
    {
        if (page < 1)
        {
            throw new ValidationException(nameof(page), "Page must be at least 1.");
        }

        if (pageSize < 1 || pageSize > 100)
        {
            throw new ValidationException(nameof(pageSize), "Page size must be between 1 and 100.");
        }

        return _db.Ingredients
       .AsNoTracking() // вимикає відстеження, короче це {get;} 
       .Where(i => i.CategoryID == categoryID)
       .OrderByDescending(i => i.Price)
       .ThenBy(i => i.ID)
       .Skip((page - 1) * pageSize)
       .Take(pageSize)
       .ToList();
    }
    public List<Ingredient> SearchIngredientsByName(string searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            throw new ValidationException(nameof(searchText), "Text must not be empty.");
        }

        var escaped = searchText
       .Replace("\\", "\\\\")
       .Replace("%", "\\%")
       .Replace("_", "\\_");

        var pattern = $"%{escaped}%";

         return _db.Ingredients
         .AsNoTracking()
         .Where(i => EF.Functions.ILike(i.Name, pattern, "\\"))
         .OrderBy(i => i.Name)
         .ToList();
    }
    public List<TopIngredientRow> GetTopIngredientsByMonth()
    {
        string pathToSQL = Path.Combine(AppContext.BaseDirectory, "Sql", "TopIngredientsByMonth.sql");
        string sql = File.ReadAllText(pathToSQL);
        return _db.Database
            .SqlQueryRaw<TopIngredientRow>(sql)
            .ToList();
    }
}