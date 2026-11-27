namespace images_service.Controllers;

using images_service.Models;
using images_service.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/images")]
public sealed class ImageController(IImageService service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List images")]
    [EndpointDescription("Returns a paginated list of images with optional thumbnail format filtering.")]
    [ProducesResponseType<List<ImageDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ImageDto>>> GetImagesAsync([FromQuery] ListImagesQuery query, CancellationToken cancellationToken)
    {
        var images = await service.GetImagesAsync(query, cancellationToken);
        return Ok(images);
    }

    [HttpGet("{imageId:guid}", Name = "GetImageById")]
    [EndpointSummary("Get an image")]
    [EndpointDescription("Returns an image and its generated thumbnail metadata.")]
    [ProducesResponseType<ImageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ImageDto>> GetImageAsync([FromRoute] Guid imageId, CancellationToken cancellationToken)
    {
        var image = await service.GetImageAsync(imageId, cancellationToken);
        return image is null ? NotFound() : Ok(image);
    }

    [HttpGet("{imageId:guid}/thumbnails")]
    [EndpointSummary("List image thumbnails")]
    [EndpointDescription("Returns the thumbnail variants for the specified image.")]
    [ProducesResponseType<List<ThumbnailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ThumbnailDto>>> GetThumbnailsAsync([FromRoute] Guid imageId, CancellationToken cancellationToken)
    {
        var image = await service.GetImageAsync(imageId, cancellationToken);
        return image is null ? NotFound() : Ok(image.Thumbnails);
    }

    [HttpGet("{imageId:guid}/files")]
    [EndpointSummary("Download an image or thumbnail")]
    [EndpointDescription("Returns the original image when format is omitted, or the selected thumbnail.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetImageFileAsync([FromRoute] Guid imageId, [FromQuery] string? format, CancellationToken cancellationToken)
    {
        var file = await service.GetImageFileAsync(imageId, format, cancellationToken);
        return file is null ? NotFound() : PhysicalFile(file.FullPath, file.ContentType, file.DownloadName);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [EndpointSummary("Upload an image")]
    [EndpointDescription("Validates and stores an image, then generates configured thumbnails.")]
    [ProducesResponseType<ImageDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ImageDto>> UploadAsync([FromForm] UploadRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var image = await service.UploadAsync(request, cancellationToken);

            return CreatedAtRoute("GetImageById", new { imageId = image.Id }, image);
        }
        catch (ArgumentException exception)
        {
            return Problem(
                title: "Invalid image",
                detail: exception.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpDelete("{imageId:guid}")]
    [EndpointSummary("Delete an image")]
    [EndpointDescription("Deletes an image and its generated thumbnails.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync([FromRoute] Guid imageId, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(imageId, cancellationToken);
        return NoContent();
    }

    [HttpGet("health/live")]
    public IActionResult Live() => Ok(new
    {
        service = "images_service",
        status = "live",
        timestamp = DateTime.UtcNow
    });
}
