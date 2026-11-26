namespace images_service.Data.EntityConfigurations;

using images_service.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ThumbnailConfiguration : IEntityTypeConfiguration<Thumbnail>
{
    public void Configure(EntityTypeBuilder<Thumbnail> builder)
    {
        builder.HasKey(t => t.Id);

        builder.HasOne(t => t.Image)
            .WithMany(i => i.Thumbnails)
            .HasForeignKey(t => t.ImageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(t => t.Format)
            .WithMany(f => f.Thumbnails)
            .HasForeignKey(t => t.FormatId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t => t.HasCheckConstraint("CK_Thumbnail_Extension", "extension IN ('jpg', 'jpeg', 'png', 'webp')"));

        builder.HasIndex(t => new { t.ImageId, t.FormatId }).IsUnique();
    }
}
