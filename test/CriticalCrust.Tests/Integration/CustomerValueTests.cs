public class CustomerValueTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public CustomerValueTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private void Pay(int orderId)
    {
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);
        var order = db.Orders.Single(o => o.ID == orderId);
        order = service.ChangeStatus(orderId, OrderStatus.Processing, order.Version);
        service.ChangeStatus(orderId, OrderStatus.Paid, order.Version);
    }

    [Fact]
    public void GetCustomerValue_CountsOnlyPaidOrders_AndCalculatesTotals()
    {
        using (var db = _fixture.CreateContext())
        {
            TestData.SeedCustomerAndIngredient(db);
            TestData.CreateOrder(db, 3);
            TestData.CreateOrder(db, 1);
            TestData.CreateOrder(db, 5);
        }
        Pay(1);
        Pay(2);

        using var queryDb = _fixture.CreateContext();
        var rows = new OrderService(queryDb).GetCustomerValue();

        var row = Assert.Single(rows);
        Assert.Equal("Mattew", row.Name);
        Assert.Equal(2, row.OrderCount);
        Assert.Equal(800m, row.TotalSpent);
        Assert.Equal(400m, row.AverageOrderValue);
        Assert.Equal("Intermediate", row.CustomerTier);
    }

    [Fact]
    public void GetCustomerValue_NoPaidOrders_ReturnsEmpty()
    {
        using (var db = _fixture.CreateContext())
        {
            TestData.SeedCustomerAndIngredient(db);
            TestData.CreateOrder(db, 2);
        }

        using var queryDb = _fixture.CreateContext();
        var rows = new OrderService(queryDb).GetCustomerValue();

        Assert.Empty(rows);
    }
}