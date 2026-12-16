using Microsoft.EntityFrameworkCore;

public class DeleteRecipeTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public DeleteRecipeTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private (int recipe1Id, int recipe2Id, int ingId, int tasteId) SeedTwoRecipes()
    {
        using var db = _fixture.CreateContext();
        var cat = new Category { Name = "М'ясо" };
        var unit = new Unit { Name = "г" };
        var ing = new Ingredient { Name = "Пепероні", Price = 340m, PackSize = 500m, Category = cat, Unit = unit };
        var taste = new Taste { Name = "Гострий" };
        db.Ingredients.Add(ing);
        db.Tastes.Add(taste);
        db.SaveChanges();

        var service = new RecipeService(db);
        var r1 = service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Пепероні 1",
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing.ID, Quantity = 90m } },
            TasteIDs = new List<int> { taste.ID }
        });
        var r2 = service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Пепероні 2",
            Items = new List<RecipeItemRequest> { new() { IngredientID = ing.ID, Quantity = 120m } },
            TasteIDs = new List<int> { taste.ID }
        });

        return (r1.ID, r2.ID, ing.ID, taste.ID);
    }

    [Fact]
    public void DeleteRecipe_ExistingRecipe_DeletesRecipeItemsAndTastes_KeepsOtherRecipeAndLookups()
    {
        var (recipe1Id, recipe2Id, ingId, tasteId) = SeedTwoRecipes();

        using (var db = _fixture.CreateContext())
        {
            new RecipeService(db).DeleteRecipe(recipe1Id);
        }

        using var verifyDb = _fixture.CreateContext();
        var remainingRecipe = Assert.Single(verifyDb.Recipes);
        Assert.Equal(recipe2Id, remainingRecipe.ID);

        var remainingItem = Assert.Single(verifyDb.RecipeItemQuantities);
        Assert.Equal(recipe2Id, remainingItem.RecipeID);

        var remainingTasteLink = Assert.Single(verifyDb.RecipeTastes);
        Assert.Equal(recipe2Id, remainingTasteLink.RecipeID);

        Assert.Single(verifyDb.Ingredients.Where(i => i.ID == ingId));
        Assert.Single(verifyDb.Tastes.Where(t => t.ID == tasteId));
    }

    [Fact]
    public void DeleteRecipe_NonExistentRecipe_SucceedsSilently()
    {
        using var db = _fixture.CreateContext();
        var exception = Record.Exception(() => new RecipeService(db).DeleteRecipe(9999));
        Assert.Null(exception);
    }

    [Fact]
    public void DeleteTaste_UsedInRecipe_RejectedByRestrictForeignKey()
    {
        var (_, _, _, tasteId) = SeedTwoRecipes();

        using var db = _fixture.CreateContext();
        var taste = db.Tastes.Single(t => t.ID == tasteId);
        db.Tastes.Remove(taste);

        var ex = Assert.Throws<DbUpdateException>(() => db.SaveChanges());
        Assert.IsType<ConflictException>(DbExceptionMapper.Map(ex, nameof(Taste)));
    }

    [Fact]
    public void DeleteIngredient_UsedInRecipe_RejectedByRestrictForeignKey()
    {
        var (_, _, ingId, _) = SeedTwoRecipes();

        using var db = _fixture.CreateContext();
        var ing = db.Ingredients.Single(i => i.ID == ingId);
        db.Ingredients.Remove(ing);

        var ex = Assert.Throws<DbUpdateException>(() => db.SaveChanges());
        Assert.IsType<ConflictException>(DbExceptionMapper.Map(ex, nameof(Ingredient)));
    }
}
