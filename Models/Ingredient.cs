public class Ingredient
{
    public int ID {get; set;}
    public string Name {get; set;} = null!;
    public decimal Price {get; set;}
    public decimal PackSize {get; set;}
    public int CategoryID {get; set;}
    public Category Category {get; set;} = null!;
    public int UnitID {get; set;}
    public Unit Unit {get; set;} = null!;
    public DateTimeOffset? DeletedAt {get; set;}
}