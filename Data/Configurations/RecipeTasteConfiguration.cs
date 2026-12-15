using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class RecipeTasteConfiguration : IEntityTypeConfiguration<RecipeTaste>
{
    public void Configure(EntityTypeBuilder<RecipeTaste> builder)
    {
        builder.HasOne(rt => rt.Recipe)
            .WithMany(r => r.RecipeTastes)
            .HasForeignKey(rt => rt.RecipeID)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rt => rt.Taste)
            .WithMany()
            .HasForeignKey(rt => rt.TasteID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
