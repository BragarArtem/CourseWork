public record RecipeIngredientDto(
    int IngredientID,
    string IngredientName,
    decimal Quantity,
    string UnitName,
    bool IsArchived
);
