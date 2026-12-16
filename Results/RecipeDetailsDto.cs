public record RecipeDetailsDto(
    int ID,
    string Name,
    string? Description,
    int Version,
    List<RecipeIngredientDto> Ingredients,
    List<string> Tastes
);
