
public class TopIngredientsByMonthTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public TopIngredientsByMonthTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    [Fact]
    public void GetTopIngredientsByMonth_ReturnsTopThreePerMonthWithExactSums()
    {
        using (var setupDb = _fixture.CreateContext())
        {
            var category = new Category { Name = "Сири" };
            var unit = new Unit { Name = "г" };
            var customer = new Customer { Name = "Тест" };

            var make = (string name, decimal price) => new Ingredient
            {
                Name = name,
                Price = price,
                PackSize = 1000m,
                Category = category,
                Unit = unit
            };

            var parmesan = make("Пармезан", 300m);
            var mozzarella = make("Моцарела", 100m);
            var ricotta = make("Рікота", 200m);
            var mascarpone = make("Маскарпоне", 150m);
            var feta = make("Бринза", 50m);

            var november = new Order
            {
                Customer = customer,
                CreatedAt = new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero),
                Status = OrderStatus.Created,
                Items =
                {
                    new ItemQuantity { Ingredient = parmesan, Quantity = 5 },
                    new ItemQuantity { Ingredient = mozzarella, Quantity = 4 },
                    new ItemQuantity { Ingredient = ricotta, Quantity = 3 },
                    new ItemQuantity { Ingredient = mascarpone, Quantity = 2 },
                    new ItemQuantity { Ingredient = feta, Quantity = 1 }
                }
            };

            var december = new Order
            {
                Customer = customer,
                CreatedAt = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero),
                Status = OrderStatus.Created,
                Items =
                {
                    new ItemQuantity { Ingredient = mozzarella, Quantity = 2 }
                }
            };

            setupDb.Orders.AddRange(november, december);
            setupDb.SaveChanges();
        }

        using var db = _fixture.CreateContext();
        var rows = new IngredientService(db).GetTopIngredientsByMonth();

        Assert.Equal(4, rows.Count);

        var novemberRows = rows.Where(r => r.Month.Month == 11).OrderBy(r => r.Rank).ToList();
        Assert.Equal(new[] { "Пармезан", "Моцарела", "Рікота" }, novemberRows.Select(r => r.IngredientName));
        Assert.Equal(new[] { 5, 4, 3 }, novemberRows.Select(r => r.PacksOrdered));
        Assert.Equal(new[] { 1500m, 400m, 600m }, novemberRows.Select(r => r.Revenue));
        Assert.Equal(new long[] { 1L, 2L, 3L }, novemberRows.Select(r => r.Rank));

        var decemberRow = Assert.Single(rows, r => r.Month.Month == 12);
        Assert.Equal("Моцарела", decemberRow.IngredientName);
        Assert.Equal(2, decemberRow.PacksOrdered);
        Assert.Equal(200m, decemberRow.Revenue);
        Assert.Equal(1L, decemberRow.Rank);
    }
}