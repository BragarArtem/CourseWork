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
        SeedCustomerAndIngredient();
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);
        var request = BuildRequest(new OrderLineRequest { IngredientID = 1, Quantity = 3 });

        var order = service.CreateOrder(request);

        Assert.Single(order.Items);
        Assert.Equal(OrderStatus.Created, order.Status);

        using var verifyDb = _fixture.CreateContext();
        Assert.Single(verifyDb.Orders);
        Assert.Single(verifyDb.ItemQuantities);
    }

    [Fact]
    public void CreateOrder_UnknownCustomer_ThrowsNotFound()
    {
        using (var setupDb = _fixture.CreateContext())
        {
            setupDb.Ingredients.Add(new Ingredient
            {
                Name = "Цукор Повна чаша",
                Price = 300,
                PackSize = 1,
                Category = new Category { Name = "Цукор" },
                Unit = new Unit { Name = "Кілограм" }
            });
            setupDb.SaveChanges();
        }
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);
        var request = BuildRequest(new OrderLineRequest { IngredientID = 1, Quantity = 4 });

        Assert.Throws<NotFoundException>(() => service.CreateOrder(request));

        AssertNothingSaved();
    }
    private void SeedCustomerAndIngredient()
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
    }

    private static CreateOrderRequest BuildRequest(params OrderLineRequest[] lines)
    {
        return new CreateOrderRequest { CustomerID = 1, Items = lines.ToList() };
    }

    private void AssertNothingSaved()
    {
        using var verifyDb = _fixture.CreateContext();
        Assert.Empty(verifyDb.Orders);
        Assert.Empty(verifyDb.ItemQuantities);
    }
        [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateOrder_NonPositiveQuantity_ThrowsValidationException(int quantity)
    {
        SeedCustomerAndIngredient();
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);
        var request = BuildRequest(new OrderLineRequest { IngredientID = 1, Quantity = quantity });

        Assert.Throws<ValidationException>(() => service.CreateOrder(request));

        AssertNothingSaved();
    }

    [Fact]
    public void CreateOrder_EmptyItems_ThrowsValidationException()
    {
        SeedCustomerAndIngredient();
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);
        var request = BuildRequest();

        Assert.Throws<ValidationException>(() => service.CreateOrder(request));

        AssertNothingSaved();
    }

    [Fact]
    public void CreateOrder_DuplicateIngredient_ThrowsValidationException()
    {
        SeedCustomerAndIngredient();
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);
        var request = BuildRequest(
            new OrderLineRequest { IngredientID = 1, Quantity = 1 },
            new OrderLineRequest { IngredientID = 1, Quantity = 2 });

        Assert.Throws<ValidationException>(() => service.CreateOrder(request));

        AssertNothingSaved();
    }

    [Fact]
    public void CreateOrder_UnknownIngredient_ThrowsValidationException()
    {
        SeedCustomerAndIngredient();
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);
        var request = BuildRequest(new OrderLineRequest { IngredientID = 999, Quantity = 1 });

        Assert.Throws<ValidationException>(() => service.CreateOrder(request));

        AssertNothingSaved();
    }

    [Fact]
    public void CreateOrder_ArchivedIngredient_ThrowsValidationException()
    {
        SeedCustomerAndIngredient();
        using (var setupDb = _fixture.CreateContext())
        {
            var ingredient = setupDb.Ingredients.Single();
            ingredient.DeletedAt = DateTimeOffset.UtcNow;
            setupDb.SaveChanges();
        }
        using var db = _fixture.CreateContext();
        var service = new OrderService(db);
        var request = BuildRequest(new OrderLineRequest { IngredientID = 1, Quantity = 1 });

        Assert.Throws<ValidationException>(() => service.CreateOrder(request));

        AssertNothingSaved();
    }
}