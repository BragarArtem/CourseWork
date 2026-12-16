using Microsoft.EntityFrameworkCore;

public class DbFixture
{
    public DbFixture()
    {
        Environment.SetEnvironmentVariable("POSTGRES_DB", "crust_test");
        using var db = new CrustContext();
        db.Database.Migrate();
    }
    public CrustContext CreateContext()
    {
        return new CrustContext();
    }
    public void Reset()
    {   
        using var db = new CrustContext();
        db.Database.ExecuteSqlRaw(
            "TRUNCATE TABLE \"Orders\", \"Customers\",\"Ingredients\",\"Categories\",\"Units\",\"Recipes\",\"RecipeItemQuantities\",\"ItemQuantities\",\"Tastes\",\"RecipeTastes\" RESTART IDENTITY CASCADE");
    }
}