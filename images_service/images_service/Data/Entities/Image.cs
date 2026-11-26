namespace images_service.Data.Entities;

public class Image : ImageInfo
{
    public Guid Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public Guid? OwnerId { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<Thumbnail> Thumbnails { get; set; } = new List<Thumbnail>();
}
