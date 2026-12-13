using Microsoft.EntityFrameworkCore;
[Index(nameof(Email), IsUnique = true)]
public class Customer
{
    public int ID {get; set;}
    public string Name {get;set;} = null!;
    public string? Phone {get;set;}
    public string? Email {get;set;}
    public string? City {get; set;}
    public string? Street {get; set;}
    public string? Building {get; set;}
    public List<Order> Orders {get; set;} = new();
}