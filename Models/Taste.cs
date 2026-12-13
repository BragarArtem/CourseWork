using Microsoft.EntityFrameworkCore;
[Index(nameof(Name), IsUnique = true)]
public class Taste
{
    public int ID {get; set;}
    public string Name {get; set;} = null!;
}