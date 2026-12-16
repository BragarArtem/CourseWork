public class RecipeQueriesTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public RecipeQueriesTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    [Fact]
    public void GetRecipesByTaste_CaseInsensitive_SortedAndPaginated()
    {
        using (var db = _fixture.CreateContext())
        {
            var cat = new Category { Name = "Соуси" };
            var unit = new Unit { Name = "мл" };
            var ing = new Ingredient { Name = "Томатний соус", Price = 100m, PackSize = 500m, Category = cat, Unit = unit };
            var spicy = new Taste { Name = "Гострий" };
            var meat = new Taste { Name = "М'ясний" };
            db.Ingredients.Add(ing);
            db.Tastes.AddRange(spicy, meat);
            db.SaveChanges();

            var service = new RecipeService(db);
            service.CreateRecipe(new CreateRecipeRequest
            {
                Name = "Пепероні",
                Items = new List<RecipeItemRequest> { new() { IngredientID = ing.ID, Quantity = 100m } },
                TasteIDs = new List<int> { spicy.ID, meat.ID }
            });
            service.CreateRecipe(new CreateRecipeRequest
            {
                Name = "Діабло",
                Items = new List<RecipeItemRequest> { new() { IngredientID = ing.ID, Quantity = 100m } },
                TasteIDs = new List<int> { spicy.ID }
            });
            service.CreateRecipe(new CreateRecipeRequest
            {
                Name = "Чілі",
                Items = new List<RecipeItemRequest> { new() { IngredientID = ing.ID, Quantity = 100m } },
                TasteIDs = new List<int> { spicy.ID }
            });
        }

        using var queryDb = _fixture.CreateContext();
        var queryService = new RecipeService(queryDb);

        var page1 = queryService.GetRecipesByTaste("гострий", pageNumber: 1, pageSize: 2);
        var page2 = queryService.GetRecipesByTaste("ГОСТРИЙ", pageNumber: 2, pageSize: 2);

        Assert.Equal(new[] { "Діабло", "Пепероні" }, page1.Select(r => r.Name).ToArray());
        Assert.Equal(new[] { "Гострий", "М'ясний" }, page1[1].Tastes);

        var last = Assert.Single(page2);
        Assert.Equal("Чілі", last.Name);
    }

    [Fact]
    public void GetRecipeDetails_IncludesArchivedIngredient_MarkedAsArchived()
    {
        int recipeId;
        int archivedIngId;

        using (var db = _fixture.CreateContext())
        {
            var cat = new Category { Name = "Сири" };
            var unit = new Unit { Name = "г" };
            var activeIng = new Ingredient { Name = "Моцарела", Price = 290m, PackSize = 1000m, Category = cat, Unit = unit };
            var toArchive = new Ingredient { Name = "Дор Блю", Price = 410m, PackSize = 500m, Category = cat, Unit = unit };
            var taste = new Taste { Name = "Сирний" };
            db.Ingredients.AddRange(activeIng, toArchive);
            db.Tastes.Add(taste);
            db.SaveChanges();

            archivedIngId = toArchive.ID;

            var created = new RecipeService(db).CreateRecipe(new CreateRecipeRequest
            {
                Name = "Сирна Легенда",
                Items = new List<RecipeItemRequest>
                {
                    new() { IngredientID = activeIng.ID, Quantity = 100m },
                    new() { IngredientID = toArchive.ID, Quantity = 60m }
                },
                TasteIDs = new List<int> { taste.ID }
            });
            recipeId = created.ID;

            // Архівуємо інгредієнт після створення рецепта
            toArchive.DeletedAt = DateTimeOffset.UtcNow;
            db.SaveChanges();
        }

        using var queryDb = _fixture.CreateContext();
        var details = new RecipeService(queryDb).GetRecipeDetails(recipeId);

        Assert.Equal(2, details.Ingredients.Count);
        var archivedLine = details.Ingredients.Single(i => i.IngredientID == archivedIngId);
        Assert.True(archivedLine.IsArchived);
        Assert.Equal("г", archivedLine.UnitName);
        Assert.Equal(60m, archivedLine.Quantity);

        var activeLine = details.Ingredients.Single(i => i.IngredientID != archivedIngId);
        Assert.False(activeLine.IsArchived);
    }

    [Fact]
    public void GetRecipeDetails_UnknownRecipe_ThrowsNotFoundException()
    {
        using var db = _fixture.CreateContext();
        Assert.Throws<NotFoundException>(() => new RecipeService(db).GetRecipeDetails(9999));
    }
}
