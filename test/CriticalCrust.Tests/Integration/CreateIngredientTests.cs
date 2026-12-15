using Microsoft.EntityFrameworkCore;

public class CreateIngredientTests : IClassFixture<DbFixture>
{
    private readonly DbFixture _fixture;
    
    private void AssertNothingSaved()
    {
        using var verifyDb = _fixture.CreateContext();
        Assert.Empty(verifyDb.Ingredients);
        Assert.Empty(verifyDb.Categories);
        Assert.Empty(verifyDb.Units);
    }

    public CreateIngredientTests(DbFixture fixture)
    {
        _fixture = fixture;
        _fixture.Reset();
    }

    [Fact]
    public void CreateIngredient_NewCategoryAndUnit_SavesAll()
    {
        using var db = _fixture.CreateContext();
        var service = new IngredientService(db);

        service.CreateIngredient("Моцарела", 290, 1000, "Сири", "г");

        using var verifyDb = _fixture.CreateContext();
        Assert.Single(verifyDb.Ingredients);
        Assert.Single(verifyDb.Categories);
        Assert.Single(verifyDb.Units);
    }

    [Fact]
    public void CreateIngredient_NegativePrice_ThrowsAndSavesNothing()
    {
        using var db = _fixture.CreateContext();
        var service = new IngredientService(db);

        Assert.Throws<ValidationException>(() =>
        service.CreateIngredient(
            name: "Сіль",
            price: -10.0m,
            packSize: 1.0m,
            categoryName: "Спеції",
            unitName: "г"
            )
        );

        AssertNothingSaved();
    }
    
    [Fact]
    public void CreateIngredient_ExistingCategoryAndUnit_ReusesThem()
    {
        using var db = _fixture.CreateContext();
        var service = new IngredientService(db);

        using var verifyDb = _fixture.CreateContext();

        service.CreateIngredient(
          name: "Моцарела",
          price: 100m,
          packSize: 0.6m,
          categoryName: " сири ",
          unitName: "г"
        );

        service.CreateIngredient(
         name: "Пармезан",
         price: 180m,
         packSize: 1.0m,
         categoryName: "Сири",
         unitName: "Г"
        );

        Assert.Equal(2,verifyDb.Ingredients.Count());
        Assert.Single(verifyDb.Categories);
        Assert.Single(verifyDb.Units);
    }
   
    [Fact]
    public void CreateIngredient_ZeroPackSize_ThrowsAndSavesNothing()
    {

        using var db = _fixture.CreateContext();
        var service = new IngredientService(db);

        Assert.Throws<ValidationException>(() =>
       service.CreateIngredient(
         name: "Пармезан",
         price: 180m,
         packSize: 0,
         categoryName: "Сири",
         unitName: "Г"
        )
     );
        
        AssertNothingSaved();
    }
   
    [Fact]
    public void CreateIngredient_DbError_RollsBackEverything()
    {
        using var db = _fixture.CreateContext();
        var service = new IngredientService(db);
      
        Assert.Throws<DbUpdateException>(() =>
      service.CreateIngredient(
        name: "Гірчиця",
        price: 100_000_000m,
        packSize: 1.0m,
        categoryName: "Соуси",
        unitName: "Г"
   )
     );
        AssertNothingSaved();
    }
    
    [Fact]
    public void CreateIngredient_DuplicateActiveName()
    {

        using var db = _fixture.CreateContext()
        {
            var service = new IngredientService(db);
            service.CreateIngredient("Моцарела", 290m, 1000m, "Сири", "г");
        }

        using var db = _fixture.CreateContext()
        {
            var service = new IngredientService(db);

            Assert.Throws<ConflictException>(() =>
                service.CreateIngredient("Моцарела", 350m, 500m, "Сири", "г"));
        }

        using var verifyDb = _fixture.CreateContext();
        var ingredient = Assert.Single(verifyDb.Ingredients);
        Assert.Equal(290m, ingredient.Price);
        Assert.Equal(1000m, ingredient.PackSize);
        Assert.Null(ingredient.DeletedAt);
    }

    [Fact]
    public void ReplaceIngredientUnit_ValidRequest_ArchivesOldAndCreatesNewWithBothIЧDs()
    {
        int oldIngredientId;
        int newUnitId;

        service.CreateIngredient(
           
    }
}