using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.Property(r => r.Name)
            .IsRequired();

        builder.Property(r => r.Description)
            .IsRequired(false);

        builder.Property(r => r.Version)
            .IsRequired()
            .HasDefaultValue(1);
    }
}
