public class RecipeServiceValidationTests
{
    private static RecipeService CreateServiceWithoutDb() => new RecipeService(null!, null!);

    [Fact]
    public void CreateRecipe_NullRequest_ThrowsValidationException()
    {
        var service = CreateServiceWithoutDb();
        Assert.Throws<ValidationException>(() => service.CreateRecipe(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateRecipe_BlankName_ThrowsValidationException(string name)
    {
        var service = CreateServiceWithoutDb();
        Assert.Throws<ValidationException>(() => service.CreateRecipe(new CreateRecipeRequest
        {
            Name = name,
            Items = new List<RecipeItemRequest> { new() { IngredientID = 1, Quantity = 10m } }
        }));
    }

    [Fact]
    public void CreateRecipe_DuplicateTasteIds_ThrowsValidationException()
    {
        var service = CreateServiceWithoutDb();
        Assert.Throws<ValidationException>(() => service.CreateRecipe(new CreateRecipeRequest
        {
            Name = "Тест",
            Items = new List<RecipeItemRequest> { new() { IngredientID = 1, Quantity = 10m } },
            TasteIDs = new List<int> { 1, 1 }
        }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ReplaceRecipeItems_NonPositiveVersion_ThrowsValidationException(int version)
    {
        var service = CreateServiceWithoutDb();
        Assert.Throws<ValidationException>(() => service.ReplaceRecipeItems(1, new UpdateRecipeItemsRequest
        {
            ExpectedVersion = version,
            Items = new List<RecipeItemRequest> { new() { IngredientID = 1, Quantity = 10m } }
        }));
    }

    [Theory]
    [InlineData("", 1, 10)]
    [InlineData("Гострий", 0, 10)]
    [InlineData("Гострий", 1, 0)]
    public void GetRecipesByTaste_InvalidArguments_ThrowsValidationException(string taste, int page, int size)
    {
        var service = CreateServiceWithoutDb();
        Assert.Throws<ValidationException>(() => service.GetRecipesByTaste(taste, page, size));
    }
}
