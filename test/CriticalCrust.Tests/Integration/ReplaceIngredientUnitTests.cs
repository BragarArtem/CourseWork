using Microsoft.EntityFrameworkCore;

public class ReplaceIngredientUnitTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;

    public ReplaceIngredientUnitTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    private (int IngredientId, int UnitId, int? SecondUnitId) SeedIngredient(
        string name = "Моцарела",
        decimal price = 290m,
        decimal packSize = 1000m,
        string categoryName = "Сири",
        string unitName = "г",
        string? secondUnitName = null,
        DateTimeOffset? deletedAt = null)
    {
        using var setupDb = _fixture.CreateContext();

        var category = new Category { Name = categoryName };
        var unit = new Unit { Name = unitName };
        var ingredient = new Ingredient
        {
            Name = name,
            Price = price,
            PackSize = packSize,
            Category = category,
            Unit = unit,
            DeletedAt = deletedAt
        };

        setupDb.Ingredients.Add(ingredient);

        Unit? secondUnit = null;
        if (secondUnitName is not null)
        {
            secondUnit = new Unit { Name = secondUnitName };
            setupDb.Units.Add(secondUnit);
        }

        setupDb.SaveChanges();

        return (ingredient.ID, unit.ID, secondUnit?.ID);
    }

    [Fact]
    public void ReplaceIngredientUnit_ValidRequest_ArchivesOldAndCreatesNewWithBothIDs()
    {
        var (oldIngredientId, _, newUnitId) = SeedIngredient(
            packSize: 10m,
            secondUnitName: "кг");

        (int OldId, int NewId) result;

        using (var db = _fixture.CreateContext())
        {
            var service = new IngredientService(db);
            result = service.ReplaceIngredientUnit(oldIngredientId, newUnitId!.Value);
        }

        Assert.Equal(oldIngredientId, result.OldId);
        Assert.NotEqual(oldIngredientId, result.NewId);

        using var verifyDb = _fixture.CreateContext();
        var oldIngredient = verifyDb.Ingredients
            .IgnoreQueryFilters()
            .Single(i => i.ID == oldIngredientId);
        var newIngredient = verifyDb.Ingredients.Single(i => i.ID == result.NewId);

        Assert.NotNull(oldIngredient.DeletedAt);
        Assert.Null(newIngredient.DeletedAt);
        Assert.Equal("Моцарела", newIngredient.Name);
        Assert.Equal(290m, newIngredient.Price);
        Assert.Equal(10m, newIngredient.PackSize);
        Assert.Equal(oldIngredient.CategoryID, newIngredient.CategoryID);
        Assert.Equal(newUnitId.Value, newIngredient.UnitID);
    }

    [Fact]
    public void ReplaceIngredientUnit_SameUnit_ThrowsValidationExceptionAndDoesNotChangeData()
    {
        var (ingredientId, unitId, _) = SeedIngredient();

        using (var db = _fixture.CreateContext())
        {
            var service = new IngredientService(db);
            Assert.Throws<ValidationException>(() =>
                service.ReplaceIngredientUnit(ingredientId, unitId));
        }

        using var verifyDb = _fixture.CreateContext();
        var savedIngredient = Assert.Single(verifyDb.Ingredients);
        Assert.Null(savedIngredient.DeletedAt);
        Assert.Equal(unitId, savedIngredient.UnitID);
    }

    [Fact]
    public void ReplaceIngredientUnit_AlreadyArchivedIngredient_ThrowsConflictException()
    {
        var (archivedIngredientId, _, newUnitId) = SeedIngredient(
            secondUnitName: "кг",
            deletedAt: DateTimeOffset.UtcNow);

        using (var db = _fixture.CreateContext())
        {
            var service = new IngredientService(db);
            Assert.Throws<ConflictException>(() =>
                service.ReplaceIngredientUnit(archivedIngredientId, newUnitId!.Value));
        }

        using var verifyDb = _fixture.CreateContext();
        Assert.Single(verifyDb.Ingredients.IgnoreQueryFilters());
    }

    [Fact]
    public void ReplaceIngredientUnit_MissingTargetUnit_ThrowsNotFoundExceptionAndKeepsActive()
    {
        var (ingredientId, _, _) = SeedIngredient();

        using (var db = _fixture.CreateContext())
        {
            var service = new IngredientService(db);
            Assert.Throws<NotFoundException>(() =>
                service.ReplaceIngredientUnit(ingredientId, 999999));
        }

        using var verifyDb = _fixture.CreateContext();
        var savedIngredient = Assert.Single(verifyDb.Ingredients);
        Assert.Null(savedIngredient.DeletedAt);
    }

    [Fact]
    public void ReplaceIngredientUnit_ExistingOrderItem_KeepsOldIngredientId()
    {
        int oldIngredientId, newUnitId, orderItemId;

        using (var setupDb = _fixture.CreateContext())
        {
            TestData.SeedCustomerAndIngredient(setupDb);
            TestData.CreateOrder(setupDb);

            var newUnit = new Unit { Name = "кг" };
            setupDb.Units.Add(newUnit);
            setupDb.SaveChanges();

            oldIngredientId = setupDb.Ingredients.Single().ID;
            newUnitId = newUnit.ID;
            orderItemId = setupDb.ItemQuantities.Single().ID;
        }

        using (var db = _fixture.CreateContext())
        {
            var service = new IngredientService(db);
            service.ReplaceIngredientUnit(oldIngredientId, newUnitId);
        }

        using var verifyDb = _fixture.CreateContext();
        var savedItemQuantity = verifyDb.ItemQuantities.Single(iq => iq.ID == orderItemId);
        Assert.Equal(oldIngredientId, savedItemQuantity.IngredientID);
    }

    [Fact]
    public async Task ReplaceIngredientUnit_RowLockedByOtherTransaction_WaitsThenConflicts()
    {
        var (ingredientId, _, newUnitId) = SeedIngredient(secondUnitName: "кг");

        using var lockDb = _fixture.CreateContext();
        using var tx = lockDb.Database.BeginTransaction();
        lockDb.Database.ExecuteSql($"""
            SELECT 
            1 FROM 
            "Ingredients" 
            WHERE "ID" = {ingredientId} 
            FOR UPDATE
            """);

        var secondCall = Task.Run(() =>
        {
            using var db = _fixture.CreateContext();
            var service = new IngredientService(db);
            return service.ReplaceIngredientUnit(ingredientId, newUnitId!.Value);
        });

        var finished = await Task.WhenAny(secondCall, Task.Delay(1000));
        Assert.NotSame(secondCall, finished);

        lockDb.Database.ExecuteSql($"""
            UPDATE 
            "Ingredients" 
            SET "DeletedAt" = now() 
            WHERE "ID" = {ingredientId}
            """);
        tx.Commit();

        await Assert.ThrowsAsync<ConflictException>(() => secondCall);
    }
}