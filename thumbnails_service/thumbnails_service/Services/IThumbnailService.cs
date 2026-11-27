namespace thumbnails_service.Services;

using shared_library.Requests;
using shared_library.Responses;

public interface IThumbnailService
{
    ImageProbe Inspect(string fullPath);

    Task<ImageInfoDto> CreateAsync(CreateThumbnailRequest request);
}
