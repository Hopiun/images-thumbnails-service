namespace images_service.Services;

using shared_library.Requests;
using shared_library.Responses;

public interface IThumbnailServiceClient
{
    
    Task<ImageProbe> InspectAsync(string fullPath, CancellationToken cancellationToken);

    Task<ImageInfoDto> CreateAsync(CreateThumbnailRequest request, CancellationToken cancellationToken);
}
