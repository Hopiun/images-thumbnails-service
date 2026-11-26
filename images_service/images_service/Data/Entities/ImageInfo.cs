namespace images_service.Data.Entities;

public abstract class ImageInfo
{
    public string Path { get; set; } = string.Empty;

    public string Extension { get; set; } = string.Empty;

    public int Width { get; set; }

    public int Height { get; set; }

    public long SizeInBytes { get; set; }
}
