public class Recipe
{
    public int ID { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int Version { get; set; } = 1;
    public List<RecipeItemQuantity> Items { get; set; } = new();
    public List<RecipeTaste> RecipeTastes { get; set; } = new();
}
