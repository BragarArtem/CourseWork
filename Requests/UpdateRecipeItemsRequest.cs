public class UpdateRecipeItemsRequest
{
    public int ExpectedVersion { get; set; }
    public List<RecipeItemRequest> Items { get; set; } = new();
}
