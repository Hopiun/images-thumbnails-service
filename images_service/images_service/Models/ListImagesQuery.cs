namespace images_service.Models;

public sealed record ListImagesQuery(int Page = 1, int PageSize = 20, string? Format = null);
