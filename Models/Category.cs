using Microsoft.EntityFrameworkCore;
Console.WriteLine("Base starting...");
[Index(nameof(Name), IsUnique = true)]
public class Category
{
    public int ID {get; set;}
    public string Name {get; set;} = null!;
}