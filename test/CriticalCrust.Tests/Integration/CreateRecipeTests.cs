using Microsoft.EntityFrameworkCore;

public class CreateRecipeTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public CreateRecipeTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private (int ing1Id, int ing2Id, int archivedIngId, int taste1Id, int taste2Id) SeedBaseData()
    {
        using var db = _fixture.CreateContext();
        var cat = new Category { Name = "Сири" };
        var unit = new Unit { Name = "г" };
        var ing1 = new Ingredient { Name = "Моцарела", Price = 290m, PackSize = 1000m, Category = cat, Unit = unit };
        var ing2 = new Ingredient { Name = "Пармезан", Price = 480m, PackSize = 500m, Category = cat, Unit = unit };
        var archived = new Ingredient
        {
            Name = "Дор Блю (архів)",
            Price = 410m,
            PackSize = 500m,
            Category = cat,
            Unit = unit,
            DeletedAt = DateTimeOffset.UtcNow
        };
        var taste1 = new Taste { Name = "Сирний" };
        var taste2 = new Taste { Name = "Класичний" };

        db.Ingredients.AddRange(ing1, ing2, archived);
        db.Tastes.AddRange(taste1, taste2);
        db.SaveChanges();

        return (ing1.ID, ing2.ID, archived.ID, taste1.ID, taste2.ID);
    }

    private void AssertNoRecipesSaved()
    {
        using var verifyDb = _fixture.CreateContext();
        Assert.Empty(verifyDb.Recipes);
        Assert.Empty(verifyDb.RecipeItemQuantities);
        Assert.Empty(verifyDb.RecipeTastes);
    }

    [Fact]
    public void CreateRecipe_ValidRequest_CreatesRecipeWithItemsAndTastes()
    {
        var (ing1, ing2, _, taste1, taste2) = SeedBaseData();

        using var db = _fixture.CreateContext();
        var service = new RecipeService(db);
        var result = service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "  Чотири Сири  ",
            Description = "Насичений сирний смак",
            Items = new List<RecipeItemRequest>
            {
                new() { IngredientID = ing1, Quantity = 150m },
                new() { IngredientID = ing2, Quantity = 50m }
            },
            TasteIDs = new List<int> { taste1, taste2 }
        });

        Assert.True(result.ID > 0);
        Assert.Equal("Чотири Сири", result.Name);
        Assert.Equal("Насичений сирний смак", result.Description);
        Assert.Equal(1, result.Version);
        Assert.Equal(2, result.Ingredients.Count);
        Assert.All(result.Ingredients, i => Assert.False(i.IsArchived));
        Assert.Equal(new[] { "Класичний", "Сирний" }, result.Tastes);

        using var verifyDb = _fixture.CreateContext();
        Assert.Single(verifyDb.Recipes);
        Assert.Equal(2, verifyDb.RecipeItemQuantities.Count());
        Assert.Equal(2, verifyDb.RecipeTastes.Count());
    }

    [Fact]
    public void CreateRecipe_NullDescription_IsAllowed()
    {
        var (ing1, _, _, taste1, _) = SeedBaseData();

        using var db = _fixture.CreateContext();
        var service = new RecipeService(db);
        var result = service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Без опису",
            Description = null,
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing1, Quantity = 100m } },
            TasteIDs = new List<int> { taste1 }
        });

        Assert.Null(result.Description);
    }

    [Fact]
    public void CreateRecipe_UnknownIngredient_ThrowsValidationException_AndSavesNothing()
    {
        var (_, _, _, taste1, _) = SeedBaseData();

        using var db = _fixture.CreateContext();
        var service = new RecipeService(db);

        Assert.Throws<ValidationException>(() => service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Неіснуючий інгредієнт",
            Items = new List<RecipeItemRequest> { new() { IngredientID = 999, Quantity = 100m } },
            TasteIDs = new List<int> { taste1 }
        }));

        AssertNoRecipesSaved();
    }

    [Fact]
    public void CreateRecipe_ArchivedIngredient_ThrowsValidationException_AndSavesNothing()
    {
        var (_, _, archivedIng, taste1, _) = SeedBaseData();

        using var db = _fixture.CreateContext();
        var service = new RecipeService(db);

        Assert.Throws<ValidationException>(() => service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Архівний інгредієнт",
            Items = new List<RecipeItemRequest> { new() { IngredientID = archivedIng, Quantity = 50m } },
            TasteIDs = new List<int> { taste1 }
        }));

        AssertNoRecipesSaved();
    }

    [Fact]
    public void CreateRecipe_DuplicateIngredient_ThrowsValidationException_AndSavesNothing()
    {
        var (ing1, _, _, taste1, _) = SeedBaseData();

        using var db = _fixture.CreateContext();
        var service = new RecipeService(db);

        Assert.Throws<ValidationException>(() => service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Дубль інгредієнта",
            Items = new List<RecipeItemRequest>
            {
                new() { IngredientID = ing1, Quantity = 50m },
                new() { IngredientID = ing1, Quantity = 75m }
            },
            TasteIDs = new List<int> { taste1 }
        }));

        AssertNoRecipesSaved();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void CreateRecipe_NonPositiveQuantity_ThrowsValidationException_AndSavesNothing(decimal qty)
    {
        var (ing1, _, _, taste1, _) = SeedBaseData();

        using var db = _fixture.CreateContext();
        var service = new RecipeService(db);

        Assert.Throws<ValidationException>(() => service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Нульова кількість",
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing1, Quantity = qty } },
            TasteIDs = new List<int> { taste1 }
        }));

        AssertNoRecipesSaved();
    }

    [Fact]
    public void CreateRecipe_EmptyItems_ThrowsValidationException_AndSavesNothing()
    {
        var (_, _, _, taste1, _) = SeedBaseData();

        using var db = _fixture.CreateContext();
        var service = new RecipeService(db);

        Assert.Throws<ValidationException>(() => service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Порожній склад",
            Items = new List<RecipeItemRequest>(),
            TasteIDs = new List<int> { taste1 }
        }));

        AssertNoRecipesSaved();
    }

    [Fact]
    public void CreateRecipe_UnknownTaste_ThrowsValidationException_AndSavesNothing()
    {
        var (ing1, _, _, _, _) = SeedBaseData();

        using var db = _fixture.CreateContext();
        var service = new RecipeService(db);

        Assert.Throws<ValidationException>(() => service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Неіснуючий смак",
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing1, Quantity = 100m } },
            TasteIDs = new List<int> { 999 }
        }));

        AssertNoRecipesSaved();
    }

    [Fact]
    public void CreateRecipe_DbConstraintViolationAfterRecipeInsert_RollsBackTransaction()
    {
        // Тест відкату за методичкою (C1): викликаємо репозиторій напряму в обхід
        // валідації сервісу, щоб помилка обмеження БД (CHECK Quantity > 0) сталася
        // вже після вставки рецепта в тій самій транзакції.
        var (ing1, _, _, _, _) = SeedBaseData();

        using (var db = _fixture.CreateContext())
        {
            var repo = new RecipeRepository(db);
            using var tx = db.Database.BeginTransaction();

            var recipe = new Recipe { Name = "Транзакційний відкат", Version = 1 };
            repo.AddRecipe(recipe);

            db.RecipeItemQuantities.Add(new RecipeItemQuantity
            {
                RecipeID = recipe.ID,
                IngredientID = ing1,
                Quantity = 0m // Порушує CK_RecipeItemQuantities_Quantity_Positive
            });

            var ex = Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            var mapped = DbExceptionMapper.Map(ex, nameof(Recipe));
            Assert.IsType<ValidationException>(mapped);

            tx.Rollback();
        }

        AssertNoRecipesSaved();
    }
}
