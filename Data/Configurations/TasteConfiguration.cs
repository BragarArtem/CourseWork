using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class TasteConfiguration : IEntityTypeConfiguration<Taste>
{
    public void Configure(EntityTypeBuilder<Taste> builder)
    {
        builder.Property(t => t.Name)
            .IsRequired();
    }
}
