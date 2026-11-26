namespace images_service.Data.EntityConfigurations;

using images_service.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ImageConfiguration : IEntityTypeConfiguration<Image>
{
    public void Configure(EntityTypeBuilder<Image> builder)
    {
        builder.HasKey(i => i.Id);

        builder.ToTable(i => i.HasCheckConstraint("CK_Image_Extension", "extension IN ('jpg', 'jpeg', 'png', 'webp')"));
    }
}
