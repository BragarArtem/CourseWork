using Microsoft.EntityFrameworkCore;
[Index(nameof(Name), IsUnique = true)]
public class Category
{
    public int ID {get; set;}
    public string Name {get; set;} = null!;
}