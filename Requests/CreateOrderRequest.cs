public class CreateOrderRequest
{
    public int CustomerID{get;set;}
    public List<OrderLineRequest> Items {get;set;} = new();
}