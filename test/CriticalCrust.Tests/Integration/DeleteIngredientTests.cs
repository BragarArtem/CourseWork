using Microsoft.EntityFrameworkCore;

public class DeleteIngredientTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public DeleteIngredientTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private int SeedIngredient()
    {
        using var setupDb = _fixture.CreateContext();
        TestData.SeedCustomerAndIngredient(setupDb);
        return setupDb.Ingredients.Single().ID;
    }

    private void Delete(int ingredientId)
    {
        using var db = _fixture.CreateContext();
        new IngredientService(db).DeleteIngredient(ingredientId);
    }

    [Fact]
    public void DeleteIngredient_Deleted_IsHiddenFromDefaultQueries()
    {
        var ingredientId = SeedIngredient();

        Delete(ingredientId);

        using var verifyDb = _fixture.CreateContext();
        Assert.Empty(verifyDb.Ingredients);
    }

    [Fact]
    public void DeleteIngredient_Deleted_IsVisibleWithIgnoreQueryFilters()
    {
        var ingredientId = SeedIngredient();

        Delete(ingredientId);

        using var verifyDb = _fixture.CreateContext();
        var ingredient = verifyDb.Ingredients.IgnoreQueryFilters().Single();
        Assert.Equal(ingredientId, ingredient.ID);
        Assert.NotNull(ingredient.DeletedAt);
    }

    [Fact]
    public void DeleteIngredient_ExistingOrder_StillReadable()
    {
        var ingredientId = SeedIngredient();
        using (var setupDb = _fixture.CreateContext())
        {
            TestData.CreateOrder(setupDb);
        }

        Delete(ingredientId);

        using var verifyDb = _fixture.CreateContext();
        var order = verifyDb.Orders
            .IgnoreQueryFilters()
            .Include(o => o.Items)
            .ThenInclude(i => i.Ingredient)
            .Single();
        var item = Assert.Single(order.Items);
        Assert.Equal(ingredientId, item.IngredientID);
        Assert.NotNull(item.Ingredient.DeletedAt);
    }
}
