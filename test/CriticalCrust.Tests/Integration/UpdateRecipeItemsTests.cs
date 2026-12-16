using Microsoft.EntityFrameworkCore;

public class UpdateRecipeItemsTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public UpdateRecipeItemsTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private (int recipeId, int ing1Id, int ing2Id, int archivedIngId) SeedRecipeAndIngredients()
    {
        using var db = _fixture.CreateContext();
        var cat = new Category { Name = "Овочі" };
        var unit = new Unit { Name = "г" };
        var ing1 = new Ingredient { Name = "Томати", Price = 140m, PackSize = 800m, Category = cat, Unit = unit };
        var ing2 = new Ingredient { Name = "Печериці", Price = 110m, PackSize = 1000m, Category = cat, Unit = unit };
        var archived = new Ingredient
        {
            Name = "Трюфель (архів)",
            Price = 450m,
            PackSize = 250m,
            Category = cat,
            Unit = unit,
            DeletedAt = DateTimeOffset.UtcNow
        };
        var taste = new Taste { Name = "Класичний" };
        db.Ingredients.AddRange(ing1, ing2, archived);
        db.Tastes.Add(taste);
        db.SaveChanges();

        var service = new RecipeService(db);
        var created = service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Маргарита",
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing1.ID, Quantity = 120m } },
            TasteIDs = new List<int> { taste.ID }
        });

        return (created.ID, ing1.ID, ing2.ID, archived.ID);
    }

    [Fact]
    public void ReplaceRecipeItems_ValidRequest_IncrementsVersionAndReplacesItems()
    {
        var (recipeId, _, ing2Id, _) = SeedRecipeAndIngredients();

        using var db = _fixture.CreateContext();
        var updated = new RecipeService(db).ReplaceRecipeItems(recipeId, new UpdateRecipeItemsRequest
        {
            ExpectedVersion = 1,
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing2Id, Quantity = 200m } }
        });

        Assert.Equal(2, updated.Version);
        var item = Assert.Single(updated.Ingredients);
        Assert.Equal(ing2Id, item.IngredientID);
        Assert.Equal(200m, item.Quantity);
    }

    [Fact]
    public void ReplaceRecipeItems_SameIngredientWithNewQuantity_SucceedsWithoutUniqueViolation()
    {
        var (recipeId, ing1Id, ing2Id, _) = SeedRecipeAndIngredients();

        using var db = _fixture.CreateContext();
        var updated = new RecipeService(db).ReplaceRecipeItems(recipeId, new UpdateRecipeItemsRequest
        {
            ExpectedVersion = 1,
            Items = new List<RecipeItemRequest>
            {
                new() { IngredientID = ing1Id, Quantity = 250m },
                new() { IngredientID = ing2Id, Quantity = 80m }
            }
        });

        Assert.Equal(2, updated.Version);
        Assert.Equal(2, updated.Ingredients.Count);
        Assert.Equal(250m, updated.Ingredients.Single(i => i.IngredientID == ing1Id).Quantity);
    }

    [Fact]
    public void ReplaceRecipeItems_StaleVersion_ThrowsConflictException_AndKeepsOldItems()
    {
        var (recipeId, ing1Id, ing2Id, _) = SeedRecipeAndIngredients();

        using var db = _fixture.CreateContext();
        Assert.Throws<ConflictException>(() => new RecipeService(db).ReplaceRecipeItems(recipeId, new UpdateRecipeItemsRequest
        {
            ExpectedVersion = 99,
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing2Id, Quantity = 150m } }
        }));

        using var verifyDb = _fixture.CreateContext();
        var recipe = verifyDb.Recipes.Include(r => r.Items).Single(r => r.ID == recipeId);
        Assert.Equal(1, recipe.Version);
        var item = Assert.Single(recipe.Items);
        Assert.Equal(ing1Id, item.IngredientID);
        Assert.Equal(120m, item.Quantity);
    }

    [Fact]
    public void ReplaceRecipeItems_ConcurrentContexts_SecondSaveThrowsConflictException()
    {
        var (recipeId, _, ing2Id, _) = SeedRecipeAndIngredients();

        using var ctx1 = _fixture.CreateContext();
        using var ctx2 = _fixture.CreateContext();

        var versionReadBy1 = ctx1.Recipes.AsNoTracking().Single(r => r.ID == recipeId).Version;
        var versionReadBy2 = ctx2.Recipes.AsNoTracking().Single(r => r.ID == recipeId).Version;
        Assert.Equal(1, versionReadBy1);
        Assert.Equal(1, versionReadBy2);

        // Перший контекст успішно оновлює рецепт (версія 1 -> 2)
        var firstResult = new RecipeService(ctx1).ReplaceRecipeItems(recipeId, new UpdateRecipeItemsRequest
        {
            ExpectedVersion = versionReadBy1,
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing2Id, Quantity = 180m } }
        });
        Assert.Equal(2, firstResult.Version);

        // Другий контекст намагається зберегти із застарілою версією 1
        Assert.Throws<ConflictException>(() => new RecipeService(ctx2).ReplaceRecipeItems(recipeId, new UpdateRecipeItemsRequest
        {
            ExpectedVersion = versionReadBy2,
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing2Id, Quantity = 999m } }
        }));
    }

    [Fact]
    public void ReplaceRecipeItems_ArchivedIngredient_ThrowsValidationException_AndRollsBackVersion()
    {
        var (recipeId, ing1Id, _, archivedIngId) = SeedRecipeAndIngredients();

        using var db = _fixture.CreateContext();
        Assert.Throws<ValidationException>(() => new RecipeService(db).ReplaceRecipeItems(recipeId, new UpdateRecipeItemsRequest
        {
            ExpectedVersion = 1,
            Items = new List<RecipeItemRequest> { new() { IngredientID = archivedIngId, Quantity = 50m } }
        }));

        // Перевірка відкату: версія НЕ зросла, старий склад залишився цілим
        using var verifyDb = _fixture.CreateContext();
        var recipe = verifyDb.Recipes.Include(r => r.Items).Single(r => r.ID == recipeId);
        Assert.Equal(1, recipe.Version);
        var item = Assert.Single(recipe.Items);
        Assert.Equal(ing1Id, item.IngredientID);
        Assert.Equal(120m, item.Quantity);
    }
}
