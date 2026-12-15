public record RecipeCostRow(
    int RecipeID,
    string RecipeName,
    string TasteName,
    decimal TotalCost,
    long RankInTaste,
    decimal DiffFromTasteAvg
);
