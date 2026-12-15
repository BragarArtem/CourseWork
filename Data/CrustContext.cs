using Npgsql;
using Microsoft.EntityFrameworkCore;

public class CrustContext : DbContext
{
    public CrustContext()
    {
    }

    public CrustContext(DbContextOptions<CrustContext> options) : base(options)
    {
    }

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
        if (options.IsConfigured)
        {
            return;
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
            Port = 5432,
            Database = RequireEnv("POSTGRES_DB"),
            Username = RequireEnv("POSTGRES_USER"),
            Password = RequireEnv("POSTGRES_PASSWORD")
        };

        options.UseNpgsql(builder.ConnectionString);

        if (Environment.GetEnvironmentVariable("EF_LOG_SQL") == "true")
        {
            options.LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information);
        }
    }
        private static string RequireEnv(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrEmpty(value))
        {
            throw new InvalidOperationException(
                $"Environment variable {name} is not set. Copy .env.example to .env and set the variables (see README).");
        }
        return value;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CrustContext).Assembly);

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
        modelBuilder.Entity<Order>()
            .HasIndex(o => new { o.CustomerID, o.CreatedAt })
            .HasDatabaseName("IX_Orders_CustomerID_CreatedAt");
        var allowedStatuses = string.Join(",", Enum.GetNames<OrderStatus>().Select(n => $"'{n}'"));
        modelBuilder.Entity<Order>()
            .ToTable(t => t.HasCheckConstraint("CK_Order_Status", $"\"Status\" IN ({allowedStatuses})"));
        modelBuilder.Entity<Ingredient>()
            .HasQueryFilter(i => i.DeletedAt == null);
    }
}
