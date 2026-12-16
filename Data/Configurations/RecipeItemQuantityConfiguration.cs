using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class RecipeItemQuantityConfiguration : IEntityTypeConfiguration<RecipeItemQuantity>
{
    public void Configure(EntityTypeBuilder<RecipeItemQuantity> builder)
    {
        builder.ToTable(t => t.HasCheckConstraint(
    "CK_RecipeItemQuantities_Quantity_Positive",
    "\"Quantity\" > 0"));

        builder.Property(riq => riq.Quantity)
            .HasPrecision(6, 3);

        // Явний індекс за IngredientID: складений унікальний індекс (RecipeID, IngredientID)
        // не прискорює пошук «у яких рецептах використовується цей інгредієнт».
        builder.HasIndex(riq => riq.IngredientID);

        builder.HasOne(riq => riq.Recipe)
            .WithMany(r => r.Items)
            .HasForeignKey(riq => riq.RecipeID)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(riq => riq.Ingredient)
            .WithMany()
            .HasForeignKey(riq => riq.IngredientID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
