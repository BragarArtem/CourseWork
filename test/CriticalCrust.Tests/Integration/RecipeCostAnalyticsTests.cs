public class RecipeCostAnalyticsTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public RecipeCostAnalyticsTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    [Fact]
    public void GetRecipeCostAnalytics_CalculatesExactCostsRanksAndDiffFromAvg()
    {
        using (var db = _fixture.CreateContext())
        {
            var cat = new Category { Name = "База" };
            var unit = new Unit { Name = "г" };
            // Ціна за 100г: ingA = 100, ingB = 200 (архівний після створення рецепта)
            var ingA = new Ingredient { Name = "Інгредієнт А", Price = 100m, PackSize = 100m, Category = cat, Unit = unit };
            var ingB = new Ingredient { Name = "Інгредієнт Б", Price = 200m, PackSize = 100m, Category = cat, Unit = unit };
            var tasteClassic = new Taste { Name = "Класичний" };
            var tasteSpicy = new Taste { Name = "Гострий" };
            db.Ingredients.AddRange(ingA, ingB);
            db.Tastes.AddRange(tasteClassic, tasteSpicy);
            db.SaveChanges();

            var service = new RecipeService(db);

            // Рецепт 1 (Класичний): 50г ingA = 50.00
            service.CreateRecipe(new CreateRecipeRequest
            {
                Name = "Дешевий",
                Items = new List<RecipeItemRequest> { new() { IngredientID = ingA.ID, Quantity = 50m } },
                TasteIDs = new List<int> { tasteClassic.ID }
            });

            // Рецепт 2 (Класичний + Гострий): 100г ingA = 100.00
            service.CreateRecipe(new CreateRecipeRequest
            {
                Name = "Середній",
                Items = new List<RecipeItemRequest> { new() { IngredientID = ingA.ID, Quantity = 100m } },
                TasteIDs = new List<int> { tasteClassic.ID, tasteSpicy.ID }
            });

            // Рецепт 3 (Гострий): 100г ingB = 200.00 (архівуємо ingB після створення)
            service.CreateRecipe(new CreateRecipeRequest
            {
                Name = "Дорогий",
                Items = new List<RecipeItemRequest> { new() { IngredientID = ingB.ID, Quantity = 100m } },
                TasteIDs = new List<int> { tasteSpicy.ID }
            });

            ingB.DeletedAt = DateTimeOffset.UtcNow;
            db.SaveChanges();
        }

        using var queryDb = _fixture.CreateContext();
        var rows = new RecipeService(queryDb).GetRecipeCostAnalytics();

        // Очікуємо 4 рядки: 2 для "Гострий" (avg = 150.00) та 2 для "Класичний" (avg = 75.00)
        Assert.Equal(4, rows.Count);

        var spicyRows = rows.Where(r => r.TasteName == "Гострий").ToList();
        Assert.Equal(2, spicyRows.Count);
        Assert.Equal("Середній", spicyRows[0].RecipeName);
        Assert.Equal(100.00m, spicyRows[0].TotalCost);
        Assert.Equal(1, spicyRows[0].RankInTaste);
        Assert.Equal(-50.00m, spicyRows[0].DiffFromTasteAvg);

        Assert.Equal("Дорогий", spicyRows[1].RecipeName);
        Assert.Equal(200.00m, spicyRows[1].TotalCost);
        Assert.Equal(2, spicyRows[1].RankInTaste);
        Assert.Equal(50.00m, spicyRows[1].DiffFromTasteAvg);

        var classicRows = rows.Where(r => r.TasteName == "Класичний").ToList();
        Assert.Equal(2, classicRows.Count);
        Assert.Equal("Дешевий", classicRows[0].RecipeName);
        Assert.Equal(50.00m, classicRows[0].TotalCost);
        Assert.Equal(1, classicRows[0].RankInTaste);
        Assert.Equal(-25.00m, classicRows[0].DiffFromTasteAvg);

        Assert.Equal("Середній", classicRows[1].RecipeName);
        Assert.Equal(100.00m, classicRows[1].TotalCost);
        Assert.Equal(2, classicRows[1].RankInTaste);
        Assert.Equal(25.00m, classicRows[1].DiffFromTasteAvg);
    }

    [Fact]
    public void GetRecipeCostAnalytics_RecipeWithoutItems_IsExcluded()
    {
        using (var db = _fixture.CreateContext())
        {
            var taste = new Taste { Name = "Класичний" };
            var emptyRecipe = new Recipe { Name = "Порожній", Version = 1 };
            db.Tastes.Add(taste);
            db.Recipes.Add(emptyRecipe);
            db.SaveChanges();
            db.RecipeTastes.Add(new RecipeTaste { RecipeID = emptyRecipe.ID, TasteID = taste.ID });
            db.SaveChanges();
        }

        using var queryDb = _fixture.CreateContext();
        var rows = new RecipeService(queryDb).GetRecipeCostAnalytics();
        Assert.Empty(rows);
    }
}
