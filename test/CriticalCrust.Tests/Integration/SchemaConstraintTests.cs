using Microsoft.EntityFrameworkCore;
public class SchemaConstraintTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public SchemaConstraintTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    [Fact]
    public void ItemQuantity_ZeroQuantity_RejectedByCheckConstraint_AndNothingSaved()
    {
        using (var setupDb = _fixture.CreateContext())
        {
            TestData.SeedCustomerAndIngredient(setupDb);
        }

        using (var db = _fixture.CreateContext())
        {
            var order = new Order
            {
                CustomerID = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                Status = OrderStatus.Created
            };
            order.Items.Add(new ItemQuantity { IngredientID = 1, Quantity = 0 });
            db.Orders.Add(order);

            Assert.Throws<DbUpdateException>(() => db.SaveChanges());
        }

        using var verifyDb = _fixture.CreateContext();
        Assert.Empty(verifyDb.Orders);
        Assert.Empty(verifyDb.ItemQuantities);
    }

    [Fact]
    public void Ingredient_UsedInOrder_CannotBePhysicallyDeleted()
    {
        using (var db = _fixture.CreateContext())
        {
            TestData.SeedCustomerAndIngredient(db);
            TestData.CreateOrder(db);
        }

        using var deleteDb = _fixture.CreateContext();
        deleteDb.Ingredients.Remove(deleteDb.Ingredients.Single());

        Assert.Throws<DbUpdateException>(() => deleteDb.SaveChanges());
    }

    [Fact]
    public void Customer_WithOrders_CannotBePhysicallyDeleted()
    {
        using (var db = _fixture.CreateContext())
        {
            TestData.SeedCustomerAndIngredient(db);
            TestData.CreateOrder(db);
        }

        using var deleteDb = _fixture.CreateContext();
        deleteDb.Customers.Remove(deleteDb.Customers.Single());

        Assert.Throws<DbUpdateException>(() => deleteDb.SaveChanges());
    }
}