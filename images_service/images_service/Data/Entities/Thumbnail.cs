namespace images_service.Data.Entities;

public class Thumbnail : ImageInfo
{
    public Guid Id { get; set; }

    public Guid ImageId { get; set; }

    public Guid FormatId { get; set; }

    public Image? Image { get; set; }

    public ThumbnailFormat? Format { get; set; }
}
