using Microsoft.EntityFrameworkCore;
public class CrustContext : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<ItemQuantity> ItemQuantities => Set<ItemQuantity>();
    public DbSet<RecipeItemQuantity> RecipeItemQuantities => Set<RecipeItemQuantity>();
    public DbSet<Taste> Tastes => Set<Taste>();
    public DbSet<RecipeTaste> RecipeTastes => Set<RecipeTaste>();
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseNpgsql("Host=localhost;Port=5432;Database=crust;Username=postgres;Password=");
    }
}
