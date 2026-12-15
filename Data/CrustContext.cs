using Npgsql;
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
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
            Port = 5432,
            Database = Environment.GetEnvironmentVariable("POSTGRES_DB"),
            Username = Environment.GetEnvironmentVariable("POSTGRES_USER"),
            Password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")
        };
        string connectionString = builder.ConnectionString;
        options.UseNpgsql(connectionString);
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Ingredient>()
            .HasIndex(ing => ing.CategoryID)
            .HasFilter("\"DeletedAt\" IS NULL");
        modelBuilder.Entity<Ingredient>()
           .HasIndex(ing => ing.Name)
           .IsUnique()
           .HasFilter("\"DeletedAt\" IS NULL");
        modelBuilder.Entity<Ingredient>()
            .Property(ing => ing.PackSize)
            .HasPrecision(8, 3);
        modelBuilder.Entity<Ingredient>()
            .Property(ing => ing.Price)
            .HasPrecision(10, 2);
        modelBuilder.Entity<RecipeItemQuantity>()
            .Property(riq => riq.Quantity)
            .HasPrecision(6, 3);
        modelBuilder.Entity<Order>()
            .Property(o => o.Status)
            .HasConversion<string>();
        modelBuilder.Entity<ItemQuantity>()
            .Property(iq => iq.UnitPrice)
            .HasPrecision(10, 2);
        modelBuilder.Entity<ItemQuantity>()
            .HasOne(iq => iq.Ingredient)
            .WithMany()
            .HasForeignKey(iq => iq.IngredientID)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Order>()
            .HasOne(o => o.Customer)
            .WithMany(c => c.Orders)
            .HasForeignKey(o => o.CustomerID)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ItemQuantity>()
            .ToTable(o => o.HasCheckConstraint("CK_ItemQuantity_Positive", "\"Quantity\" > 0"));
        modelBuilder.Entity<Ingredient>()
            .ToTable(t => t.HasCheckConstraint("CK_Ingredient_Price_NonNegative", "\"Price\" >= 0"));
        modelBuilder.Entity<Ingredient>()
            .ToTable(p => p.HasCheckConstraint("CK_Ingredient_PackSize_Positive", "\"PackSize\" > 0"));
    }
}
