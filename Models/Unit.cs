using Microsoft.EntityFrameworkCore;
[Index(nameof(Name), IsUnique = true)]
public class Unit
{
    public int ID {get; set;}
    public string Name {get; set;} = null!;
}