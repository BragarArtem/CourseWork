using System.ComponentModel.DataAnnotations;
public class Order
{
    public int ID {get; set;}
    public int CustomerID {get; set;}
    public Customer Customer {get; set;} = null!;
    public DateTimeOffset CreatedAt {get;set;}
    public OrderStatus Status {get; set;}
    public List<ItemQuantity> Items {get; set;} = new();
    public decimal Total => Items.Sum(item => item.Quantity * item.UnitPrice ?? item.Ingredient.Price);
    [Timestamp]
    public uint Version {get; set;}
}