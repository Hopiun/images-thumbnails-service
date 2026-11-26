namespace images_service.Models;

public sealed record ImageInfoDto(string Extension, int Width, int Height, long SizeInBytes);

public sealed record ThumbnailDto(string Format, string Url, ImageInfoDto Info);

public sealed record ImageDto(Guid Id, string FileName, ImageInfoDto Info, Guid? OwnerId, DateTimeOffset CreatedAt,
    IReadOnlyList<ThumbnailDto> Thumbnails);
