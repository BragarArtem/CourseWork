public class IngredientQueryTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public IngredientQueryTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private int SeedIngredients(params (string Name, decimal Price)[] items)
    {
        using var db = _fixture.CreateContext();
        var category = new Category { Name = "Сири" };
        var unit = new Unit { Name = "г" };

        foreach (var (name, price) in items)
        {
            db.Ingredients.Add(new Ingredient
            {
                Name = name,
                Price = price,
                PackSize = 1000m,
                Category = category,
                Unit = unit
            });
        }

        db.SaveChanges();
        return category.ID;
    }

    [Fact]
    public void GetIngredientsByCategory_ReturnsMostExpensiveFirstWithPaging()
    {
        var categoryId = SeedIngredients(("Моцарела", 100m), ("Пармезан", 300m), ("Рікота", 200m));

        using var db = _fixture.CreateContext();
        var service = new IngredientService(db);

        var firstPage = service.GetIngredientsByCategory(categoryId, 1, 2);
        var secondPage = service.GetIngredientsByCategory(categoryId, 2, 2);

        Assert.Equal(new[] { "Пармезан", "Рікота" }, firstPage.Select(i => i.Name));
        Assert.Equal(new[] { "Моцарела" }, secondPage.Select(i => i.Name));
    }

    [Fact]
    public void GetIngredientsByCategory_InvalidPage_ThrowsValidationException()
    {
        using var db = _fixture.CreateContext();
        var service = new IngredientService(db);

        Assert.Throws<ValidationException>(() => service.GetIngredientsByCategory(1, 0, 10));
    }

    [Fact]
    public void SearchIngredientsByName_IgnoresCaseAndTreatsPercentAsText()
    {
        SeedIngredients(("Моцарела", 100m), ("Пармезан", 300m));

        using var db = _fixture.CreateContext();
        var service = new IngredientService(db);

        var found = service.SearchIngredientsByName("МОЦ");
        var percent = service.SearchIngredientsByName("%");

        Assert.Equal("Моцарела", Assert.Single(found).Name);
        Assert.Empty(percent);
    }

    [Fact]
    public void SearchIngredientsByName_EmptyText_ThrowsValidationException()
    {
        using var db = _fixture.CreateContext();
        var service = new IngredientService(db);

        Assert.Throws<ValidationException>(() => service.SearchIngredientsByName("   "));
    }
}
