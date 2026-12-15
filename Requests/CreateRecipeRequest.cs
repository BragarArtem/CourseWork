public class CreateRecipeRequest
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public List<RecipeItemRequest> Items { get; set; } = new();
    public List<int> TasteIDs { get; set; } = new();
}
