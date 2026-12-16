public class TopIngredientRow
{
    public int CategoryID { get; set; }
    public string CategoryName { get; set; } = null!;
    public int IngredientID { get; set; }
    public string IngredientName { get; set; } = null!;
    public DateTimeOffset Month { get; set; } 
    public int PacksOrdered { get; set; }
    public decimal Revenue { get; set; }
    public long Rank { get; set; }
}