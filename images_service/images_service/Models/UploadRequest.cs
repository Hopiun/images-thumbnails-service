namespace images_service.Models;

using System.ComponentModel.DataAnnotations;

public sealed record UploadRequest
{
    [Required]
    public IFormFile? File { get; init; }

    public string? FileName { get; init; }
}
