namespace images_service.Data.Entities;

public abstract class ImageInfo
{
    // relative to Root (n.e without Root segment) path to the image
    public string Path { get; set; } = string.Empty;

    // One of listed possible image extensions ['jpg', 'jpeg', 'png', 'webp']
    public string Extension { get; set; } = string.Empty;

    public int Width { get; set; }

    public int Height { get; set; }

    public long SizeInBytes { get; set; }
}
