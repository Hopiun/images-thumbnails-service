namespace images_service.Data.EntityConfigurations;

using images_service.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ThumbnailFormatConfiguration : IEntityTypeConfiguration<ThumbnailFormat>
{
    public void Configure(EntityTypeBuilder<ThumbnailFormat> builder)
    {
        builder.HasKey(f => f.Id);

        builder.HasIndex(f => f.Name).IsUnique();
    }
}
