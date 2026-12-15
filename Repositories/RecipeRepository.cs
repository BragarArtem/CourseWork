using Microsoft.EntityFrameworkCore;

public class RecipeRepository
{
    private readonly CrustContext _db;

    public RecipeRepository(CrustContext db)
    {
        _db = db;
    }

    public List<int> GetActiveIngredientIds(List<int> ingredientIds)
    {
        return _db.Ingredients
            .AsNoTracking()
            .Where(i => ingredientIds.Contains(i.ID) && i.DeletedAt == null)
            .Select(i => i.ID)
            .ToList();
    }

    public List<int> GetExistingTasteIds(List<int> tasteIds)
    {
        return _db.Tastes
            .AsNoTracking()
            .Where(t => tasteIds.Contains(t.ID))
            .Select(t => t.ID)
            .ToList();
    }

    public void AddRecipe(Recipe recipe)
    {
        _db.Recipes.Add(recipe);
        _db.SaveChanges();
    }

    public int TryIncrementVersion(int recipeId, int expectedVersion)
    {
        return _db.Recipes
            .Where(r => r.ID == recipeId && r.Version == expectedVersion)
            .ExecuteUpdate(setters => setters
                .SetProperty(r => r.Version, r => r.Version + 1));
    }

    public void ReplaceRecipeItems(int recipeId, List<RecipeItemQuantity> newItems)
    {
        var existingItems = _db.RecipeItemQuantities
            .Where(riq => riq.RecipeID == recipeId)
            .ToList();

        if (existingItems.Count > 0)
        {
            _db.RecipeItemQuantities.RemoveRange(existingItems);
            // Окреме збереження видалення перед вставкою:
            // пара (RecipeID, IngredientID) має унікальний індекс, тому видалення та
            // повторне додавання того самого інгредієнта з новою кількістю в одному
            // SaveChanges() може порушити унікальність у PostgreSQL.
            _db.SaveChanges();
        }

        _db.RecipeItemQuantities.AddRange(newItems);
        _db.SaveChanges();
    }

    public bool DeleteRecipe(int recipeId)
    {
        var recipe = _db.Recipes.SingleOrDefault(r => r.ID == recipeId);
        if (recipe == null)
        {
            return false;
        }

        _db.Recipes.Remove(recipe);
        _db.SaveChanges();
        return true;
    }

    public List<RecipeByTasteDto> GetRecipesByTaste(string tasteName, int pageNumber, int pageSize)
    {
        // AsNoTracking() вимикає відстеження змін у DbContext, оскільки запит лише для читання
        // і це зменшує споживання пам'яті та прискорює матеріалізацію результатів.
        return _db.Recipes
            .AsNoTracking()
            .Where(r => r.RecipeTastes.Any(rt => EF.Functions.ILike(rt.Taste.Name, tasteName)))
            .OrderBy(r => r.Name)
            .ThenBy(r => r.ID)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RecipeByTasteDto(
                r.ID,
                r.Name,
                r.RecipeTastes
                    .OrderBy(rt => rt.Taste.Name)
                    .Select(rt => rt.Taste.Name)
                    .ToList()))
            .ToList();
    }

    public RecipeDetailsDto? GetRecipeDetails(int recipeId)
    {
        // Аналіз SQL (LogTo): EF Core генерує 1 основний SELECT із LEFT JOIN на
        // RecipeItemQuantities -> INNER JOIN Ingredients -> INNER JOIN Units,
        // а також LEFT JOIN на RecipeTastes -> INNER JOIN Tastes (або 2 запити при SplitQuery).
        // IgnoreQueryFilters() обов'язковий, щоб архівовані інгредієнти (DeletedAt != null)
        // не зникали зі складу існуючих рецептів після додавання глобального фільтра роллю B.
        return _db.Recipes
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(r => r.ID == recipeId)
            .Select(r => new RecipeDetailsDto(
                r.ID,
                r.Name,
                r.Description,
                r.Version,
                r.Items
                    .OrderBy(i => i.Ingredient.Name)
                    .Select(i => new RecipeIngredientDto(
                        i.IngredientID,
                        i.Ingredient.Name,
                        i.Quantity,
                        i.Ingredient.Unit.Name,
                        i.Ingredient.DeletedAt != null))
                    .ToList(),
                r.RecipeTastes
                    .OrderBy(rt => rt.Taste.Name)
                    .Select(rt => rt.Taste.Name)
                    .ToList()))
            .SingleOrDefault();
    }

    public List<RecipeCostRow> GetRecipeCostAnalytics()
    {
        string pathToSql = Path.Combine(AppContext.BaseDirectory, "Sql", "RecipeCostAnalytics.sql");
        string sql = File.ReadAllText(pathToSql);

        // Сирий SQL не застосовує глобальний фільтр EF Core, тому архівовані інгредієнти
        // враховуються при підрахунку собівартості (коректно для історичного складу рецептів).
        return _db.Database
            .SqlQueryRaw<RecipeCostRow>(sql)
            .ToList();
    }
}
