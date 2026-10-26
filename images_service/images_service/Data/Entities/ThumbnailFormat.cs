namespace images_service.Data.Entities;

public class ThumbnailFormat
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int MaxSide { get; set; }

    public ICollection<Thumbnail> Thumbnails { get; set; } = new List<Thumbnail>();
}
