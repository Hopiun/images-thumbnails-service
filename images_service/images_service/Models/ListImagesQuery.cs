namespace images_service.Models;

// Pagination and thumbnail format filters for listing images
public sealed record ListImagesQuery(int Page = 1, int PageSize = 20, string? Format = null);
