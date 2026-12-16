public class DeleteOrderTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public DeleteOrderTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private Order CreateOrder()
    {
        using var db = _fixture.CreateContext();
        TestData.SeedCustomerAndIngredient(db);
        return TestData.CreateOrder(db, 3);
    }

    [Fact]
    public void DeleteOrder_RejectedOrder_DeletesOrderAndItsItems()
    {
        var order = CreateOrder();
        using (var db = _fixture.CreateContext())
        {
            new OrderService(db).ChangeStatus(order.ID, OrderStatus.Rejected, order.Version);
        }

        using (var db = _fixture.CreateContext())
        {
            new OrderService(db).DeleteOrder(order.ID);
        }

        using var verifyDb = _fixture.CreateContext();
        Assert.Empty(verifyDb.Orders);
        Assert.Empty(verifyDb.ItemQuantities);
        Assert.Single(verifyDb.Ingredients);
        Assert.Single(verifyDb.Customers);
    }

    [Fact]
    public void DeleteOrder_CreatedOrder_ThrowsAndKeepsOrder()
    {
        var order = CreateOrder();
        using var db = _fixture.CreateContext();

        Assert.Throws<ConflictException>(() => new OrderService(db).DeleteOrder(order.ID));

        using var verifyDb = _fixture.CreateContext();
        Assert.Single(verifyDb.Orders);
        Assert.Single(verifyDb.ItemQuantities);
    }

    [Fact]
    public void DeleteOrder_UnknownOrder_Throws()
    {
        using var db = _fixture.CreateContext();

        Assert.ThrowsAny<NotFoundException>(() => new OrderService(db).DeleteOrder(999));
    }
}