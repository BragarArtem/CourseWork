public static class OrderStatusRules
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Allowed = new()
    {
        {OrderStatus.Created, new[] {OrderStatus.Rejected, OrderStatus.Processing}},
        {OrderStatus.Processing, new[] {OrderStatus.Paid, OrderStatus.Rejected}},
        {OrderStatus.Paid, new[] {OrderStatus.Shipped}},
        {OrderStatus.Shipped, new[] {OrderStatus.Delivered}},
        {OrderStatus.Delivered, new OrderStatus[0]},
        {OrderStatus.Rejected, new OrderStatus[0]}
    };
    public static bool CanMove(OrderStatus from, OrderStatus to)
    {
        return Allowed[from].Contains(to);
    }
}