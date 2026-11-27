namespace images_service.Models;

// Metadata for an image or thumbnail
public sealed record ImageInfoDto(string Extension, int Width, int Height, long SizeInBytes);

// A generated thumbnail and its download URL
public sealed record ThumbnailDto(string Format, string Url, ImageInfoDto Info);

// An image and its available thumbnail variants
public sealed record ImageDto(Guid Id, string FileName, ImageInfoDto Info, Guid? OwnerId, DateTimeOffset CreatedAt,
    IReadOnlyList<ThumbnailDto> Thumbnails);
