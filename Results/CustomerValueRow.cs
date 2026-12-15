public class CustomerValueRow
{
    public int ID {get;set;}
    public string Name {get;set;} = null!;
    public long OrderCount {get;set;}
    public decimal TotalSpent {get;set;}
    public DateTimeOffset FirstOrder {get;set;}
    public DateTimeOffset LastOrder {get;set;}
    public decimal AverageOrderValue {get;set;}
    public long Rank {get;set;}
    public string CustomerTier {get;set;} = null!;
}