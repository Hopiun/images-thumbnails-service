namespace images_service.Services;

public sealed record ImageProbe(string Extension, int Width, int Height);

public sealed record ThumbnailResult(string Extension, int Width, int Height, long SizeInBytes);

public interface IThumbnailService
{
    ImageProbe Inspect(Stream stream);

    Task<ThumbnailResult> CreateAsync(string sourceFullPath, string targetFullPath, int maxSide, CancellationToken cancellationToken);
}
