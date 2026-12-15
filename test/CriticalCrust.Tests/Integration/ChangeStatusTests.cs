using Microsoft.EntityFrameworkCore;
public class ChangeStatusTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public ChangeStatusTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private Order CreateOrderWithOneLine()
    {
        using var db = _fixture.CreateContext();
        db.Ingredients.Add(new Ingredient
        {
            Name = "Борошно",
            Price = 200,
            PackSize = 800,
            Category = new Category { Name = "Борошно" },
            Unit = new Unit { Name = "Грам" }
        });
        db.Customers.Add(new Customer { Name = "Mattew" });
        db.SaveChanges();

        var service = new OrderService(db);
        return service.CreateOrder(new CreateOrderRequest
        {
            CustomerID = 1,
            Items = new List<OrderLineRequest>
            {
                new OrderLineRequest { IngredientID = 1, Quantity = 3 }
            }
        });
    }

    [Fact]
    public void ChangeStatus_AllowedTransition_UpdatesStatus()
    {
        var order = CreateOrderWithOneLine();
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);

        var result = service.ChangeStatus(order.ID, OrderStatus.Processing, order.Version);

        Assert.Equal(OrderStatus.Processing, result.Status);
        using var verifyDb = _fixture.CreateContext();
        Assert.Equal(OrderStatus.Processing, verifyDb.Orders.Single().Status);
    }

    [Fact]
    public void ChangeStatus_ForbiddenTransition_ThrowsAndKeepsStatus()
    {
        var order = CreateOrderWithOneLine();
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);

        Assert.Throws<ConflictException>(
            () => service.ChangeStatus(order.ID, OrderStatus.Delivered, order.Version));

        using var verifyDb = _fixture.CreateContext();
        Assert.Equal(OrderStatus.Created, verifyDb.Orders.Single().Status);
    }

    [Fact]
    public void ChangeStatus_UnknownOrder_ThrowsNotFoundException()
    {
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);

        Assert.Throws<NotFoundException>(
            () => service.ChangeStatus(999, OrderStatus.Processing, 0));
    }

    [Fact]
    public void ChangeStatus_StaleVersion_ThrowsConflictAndKeepsFirstChange()
    {
        var order = CreateOrderWithOneLine();
        uint staleVersion = order.Version;

        using (var firstDb = _fixture.CreateContext())
        {
            new OrderService(firstDb).ChangeStatus(order.ID, OrderStatus.Processing, staleVersion);
        }

        using var secondDb = _fixture.CreateContext();
        var ex = Assert.Throws<ConflictException>(
            () => new OrderService(secondDb).ChangeStatus(order.ID, OrderStatus.Rejected, staleVersion));

        Assert.Contains("Order", ex.EntityName);
        using var verifyDb = _fixture.CreateContext();
        Assert.Equal(OrderStatus.Processing, verifyDb.Orders.Single().Status);
    }

    [Fact]
    public void ChangeStatus_ToPaid_FixesUnitPriceInItems()
    {
        var order = CreateOrderWithOneLine();
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);

        order = service.ChangeStatus(order.ID, OrderStatus.Processing, order.Version);
        order = service.ChangeStatus(order.ID, OrderStatus.Paid, order.Version);

        using var verifyDb = _fixture.CreateContext();
        Assert.Equal(OrderStatus.Paid, verifyDb.Orders.Single().Status);
        Assert.Equal(200m, verifyDb.ItemQuantities.Single().UnitPrice);
    }
    [Fact]
    public void Order_Total_AfterPaid_IgnoresLaterPriceChange()
    {
        var order = CreateOrderWithOneLine();
        using (var db = _fixture.CreateContext())
        {
            var service = new OrderService(db);
            var processing = service.ChangeStatus(order.ID, OrderStatus.Processing, order.Version);
            service.ChangeStatus(order.ID, OrderStatus.Paid, processing.Version);
        }
        using (var db = _fixture.CreateContext())
        {
            var ingredient = db.Ingredients.Single();
            ingredient.Price = 999;
            db.SaveChanges();
        }
        using var verifyDb = _fixture.CreateContext();
        var loaded = verifyDb.Orders
            .Include(o => o.Items).ThenInclude(i => i.Ingredient)
            .Single();
        Assert.Equal(loaded.Items.Single().Quantity * 200m, loaded.Total);
    }
    [Fact]
    public void ChangeStatus_AfterPaid_PriceChangeDoesNotAffectUnitPrice()
    {
        var order = CreateOrderWithOneLine();
        using (var db = _fixture.CreateContext())
        {
            var service = new OrderService(db);
            order = service.ChangeStatus(order.ID, OrderStatus.Processing, order.Version);
            service.ChangeStatus(order.ID, OrderStatus.Paid, order.Version);
        }
        using (var priceDb = _fixture.CreateContext())
        {
            priceDb.Ingredients.Single().Price = 999;
            priceDb.SaveChanges();
        }

        using var verifyDb = _fixture.CreateContext();
        Assert.Equal(200m, verifyDb.ItemQuantities.Single().UnitPrice);
    }
}