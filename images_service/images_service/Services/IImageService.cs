namespace images_service.Services;

using images_service.Models;

public interface IImageService
{
    Task<List<ImageDto>> GetImagesAsync(ListImagesQuery query, CancellationToken cancellationToken);

    Task<ImageDto?> GetImageAsync(Guid imageId, CancellationToken cancellationToken);

    Task<ImageFileResult?> GetImageFileAsync(Guid imageId, string? format, CancellationToken cancellationToken);

    Task<ImageDto> UploadAsync(UploadRequest request, CancellationToken cancellationToken);

    Task DeleteAsync(Guid imageId, CancellationToken cancellationToken);
}

public sealed record ImageFileResult(string FullPath, string ContentType, string? DownloadName);
