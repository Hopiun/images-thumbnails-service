namespace images_service.Services;

using shared_library.Requests;
using shared_library.Responses;

public interface IThumbnailServiceClient
{
    
    // Sends an Inspect request to thumbnails_service and waits for the response.
    Task<ImageProbe> InspectAsync(string fullPath, CancellationToken cancellationToken);

    // Sends a CreateThumbnail request to thumbnails_service and waits for the response.
    Task<ImageInfoDto> CreateAsync(CreateThumbnailRequest request, CancellationToken cancellationToken);
}
