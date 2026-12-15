public class OrderQueriesTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public OrderQueriesTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private void CreateOrders(int count)
    {
        using var db = _fixture.CreateContext();
        TestData.SeedCustomerAndIngredient(db);
        for (int i = 0; i < count; i++)
        {
            TestData.CreateOrder(db);
        }
    }

    [Fact]
    public void GetCustomerOrders_FirstPage_ReturnsNewestFirst()
    {
        CreateOrders(3);
        using var db = _fixture.CreateContext();

        var result = new OrderService(db).GetCustomerOrders(1, 1, 2);

        Assert.Equal(new[] { 3, 2 }, result.Select(o => o.ID).ToArray());
    }

    [Fact]
    public void GetCustomerOrders_SecondPage_ReturnsRemainder()
    {
        CreateOrders(3);
        using var db = _fixture.CreateContext();

        var result = new OrderService(db).GetCustomerOrders(1, 2, 2);

        Assert.Equal(new[] { 1 }, result.Select(o => o.ID).ToArray());
    }

    [Fact]
    public void GetCustomerOrders_OtherCustomer_ReturnsEmpty()
    {
        CreateOrders(3);
        using var db = _fixture.CreateContext();

        var result = new OrderService(db).GetCustomerOrders(2, 1, 10);

        Assert.Empty(result);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    public void GetCustomerOrders_InvalidPaging_ThrowsValidationException(int page, int size)
    {
        using var db = _fixture.CreateContext();

        Assert.Throws<ValidationException>(() => new OrderService(db).GetCustomerOrders(1, page, size));
    }

    [Fact]
    public void GetOrdersByStatus_ReturnsOnlyMatchingStatus()
    {
        CreateOrders(2);
        Order first;
        using (var readDb = _fixture.CreateContext())
        {
            first = readDb.Orders.OrderBy(o => o.ID).First();
        }
        using (var db = _fixture.CreateContext())
        {
            new OrderService(db).ChangeStatus(first.ID, OrderStatus.Processing, first.Version);
        }

        using var queryDb = _fixture.CreateContext();
        var from = DateTimeOffset.UtcNow.AddHours(-1);
        var to = DateTimeOffset.UtcNow.AddHours(1);
        var result = new OrderService(queryDb).GetOrdersByStatus(OrderStatus.Created, from, to);

        Assert.Single(result);
        Assert.Equal(2, result[0].ID);
    }

    [Fact]
    public void GetOrdersByStatus_RangeInThePast_ReturnsEmpty()
    {
        CreateOrders(1);
        using var db = _fixture.CreateContext();
        var from = DateTimeOffset.UtcNow.AddDays(-10);
        var to = DateTimeOffset.UtcNow.AddDays(-5);

        var result = new OrderService(db).GetOrdersByStatus(OrderStatus.Created, from, to);

        Assert.Empty(result);
    }

    [Fact]
    public void GetOrdersByStatus_ReversedRange_ThrowsValidationException()
    {
        using var db = _fixture.CreateContext();
        var from = DateTimeOffset.UtcNow;
        var to = from.AddHours(-1);

        Assert.Throws<ValidationException>(() => new OrderService(db).GetOrdersByStatus(OrderStatus.Created, from, to));
    }
    [Fact]
    public void GetCustomerOrders_FilterByStatus_ReturnsOnlyThatStatus()
    {
        using (var setupDb = _fixture.CreateContext())
        {
            TestData.SeedCustomerAndIngredient(setupDb);
            TestData.CreateOrder(setupDb);
            var second = TestData.CreateOrder(setupDb);
            TestData.CreateOrder(setupDb);
            new OrderService(setupDb).ChangeStatus(second.ID, OrderStatus.Processing, second.Version);
        }
        using var db = _fixture.CreateContext();

        var result = new OrderService(db).GetCustomerOrders(1, 1, 10, OrderStatus.Processing);

        Assert.Equal(new[] { 2 }, result.Select(o => o.ID).ToArray());
    }

    [Fact]
    public void GetCustomerOrders_StatusWithoutOrders_ReturnsEmpty()
    {
        CreateOrders(2);
        using var db = _fixture.CreateContext();

        var result = new OrderService(db).GetCustomerOrders(1, 1, 10, OrderStatus.Delivered);

        Assert.Empty(result);
    }

    [Fact]
    public void GetOrdersWithCustomer_LoadsCustomerName()
    {
        CreateOrders(3);
        using var db = _fixture.CreateContext();

        var result = new OrderService(db).GetOrdersWithCustomer(1, 2);

        Assert.Equal(2, result.Count);
        Assert.All(result, o => Assert.Equal("Mattew", o.Customer.Name));
        Assert.Equal(new[] { 3, 2 }, result.Select(o => o.ID).ToArray());
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    public void GetOrdersWithCustomer_InvalidPaging_ThrowsValidation(int page, int size)
    {
        using var db = _fixture.CreateContext();

        Assert.Throws<ValidationException>(() => new OrderService(db).GetOrdersWithCustomer(page, size));
    }
}