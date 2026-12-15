public class OrderStatusRulesTests
{
    [Fact]
    public void IsOrderStatus_ChangeFromCreatedToProcessing_ReturnsTrue()
    {
        bool result = OrderStatusRules.CanMove(OrderStatus.Created, OrderStatus.Processing);
        Assert.True(result);
    }
    [Fact]
    public void IsOrderStatus_ChangeFromDeliveredToCreated_ReturnsFalse()
    {
        bool result = OrderStatusRules.CanMove(OrderStatus.Delivered, OrderStatus.Created);
        Assert.False(result);
    }
}