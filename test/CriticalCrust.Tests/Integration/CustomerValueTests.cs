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
        Assert.Equal(1, row.Rank);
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
    [Fact]
    public void GetCustomerValue_RanksCustomersBySpent_TiesShareRank()
    {
        using (var db = _fixture.CreateContext())
        {
            TestData.SeedCustomerAndIngredient(db);
            db.Customers.AddRange(new Customer { Name = "Anna" }, new Customer { Name = "Oleh" });
            db.SaveChanges();

            TestData.CreateOrder(db, 3);
            var service = new OrderService(db);
            service.CreateOrder(new CreateOrderRequest
            {
                CustomerID = 2,
                Items = new List<OrderLineRequest> { new OrderLineRequest { IngredientID = 1, Quantity = 5 } }
            });
            service.CreateOrder(new CreateOrderRequest
            {
                CustomerID = 3,
                Items = new List<OrderLineRequest> { new OrderLineRequest { IngredientID = 1, Quantity = 3 } }
            });
        }
        Pay(1);
        Pay(2);
        Pay(3);

        using var queryDb = _fixture.CreateContext();
        var rows = new OrderService(queryDb).GetCustomerValue();

        Assert.Equal(new[] { "Anna", "Mattew", "Oleh" }, rows.Select(r => r.Name).ToArray());
        Assert.Equal(new long[] { 1, 2, 2 }, rows.Select(r => r.Rank).ToArray());
        Assert.Equal(new[] { 1000m, 600m, 600m }, rows.Select(r => r.TotalSpent).ToArray());
    }
}