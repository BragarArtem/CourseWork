public class CreateOrderTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;
    public CreateOrderTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }
    [Fact]
    public void CreateOrder_ValidRequest_CreatesOrderWithItems()
    {
        using var db = _fixture.CreateContext();
        db.Ingredients.Add(new Ingredient
        {
            Name = "Борошно Хуторок",
            Price = 200,
            PackSize = 800,
            Category = new Category { Name = "Борошно" },
            Unit = new Unit { Name = "Грам" }
        });
        db.Customers.Add(new Customer { Name = "Mattew"});
        db.SaveChanges();
        var service = new OrderService(db);
        var request = new CreateOrderRequest
        {
            CustomerID = 1,
            Items = new List<OrderLineRequest>
            {
                new OrderLineRequest {IngredientID = 1, Quantity = 3}      
            }
        };
        var order = service.CreateOrder(request);

        using var verifyDb = _fixture.CreateContext();
        Assert.Single(verifyDb.Orders);
        Assert.Single(verifyDb.ItemQuantities);
    }
    [Fact]
    public void CreateOrder_UnknownCustomer_ThrowsArgumentException()
    {
        using var db = _fixture.CreateContext();
        db.Ingredients.Add(new Ingredient
        {
            Name = "Цукор Повна чаша",
            Price = 300,
            PackSize = 1,
            Category = new Category { Name = "Цукор" },
            Unit = new Unit { Name = "Кілограм" }
        });
        db.SaveChanges();
        var service = new OrderService(db);
        var request = new CreateOrderRequest
        {
            CustomerID = 1,
            Items = new List<OrderLineRequest>
            {
                new OrderLineRequest {IngredientID = 1, Quantity = 4}      
            }
        };
        Assert.Throws<ArgumentException>(() => service.CreateOrder(request));
        using var verifyDb = _fixture.CreateContext();
        Assert.Empty(verifyDb.Orders);
        Assert.Empty(verifyDb.ItemQuantities);
    }
}