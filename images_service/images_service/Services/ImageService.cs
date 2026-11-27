namespace images_service.Services;

using images_service.Data;
using images_service.Data.Entities;
using images_service.Models;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using shared_library.Requests;

public sealed class ImageService : IImageService
{
    private const int MaxSidePixels = 10_000;

    private const int MaxPageSize = 100;

    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    private readonly AppDbContext _context;

    private readonly IThumbnailServiceClient _thumbnailClient;

    private readonly string _root;

    public ImageService(AppDbContext context, IThumbnailServiceClient thumbnailClient, IOptions<StorageOptions> options)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(thumbnailClient);
        ArgumentNullException.ThrowIfNull(options);

        _context = context;
        _thumbnailClient = thumbnailClient;
        _root = Path.GetFullPath(options.Value.Root);
    }

    public async Task<List<ImageDto>> GetImagesAsync(ListImagesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        var images = await _context.Images
            .AsNoTracking()
            .Include(i => i.Thumbnails)
            .ThenInclude(t => t.Format)
            .OrderByDescending(i => i.CreatedAt)
            .ThenBy(i => i.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return images.Select(image => ToDto(image, query.Format)).ToList();
    }

    public async Task<ImageDto?> GetImageAsync(Guid imageId, CancellationToken cancellationToken)
    {
        var image = await _context.Images
            .AsNoTracking()
            .Include(i => i.Thumbnails)
            .ThenInclude(i => i.Format)
            .FirstOrDefaultAsync(item => item.Id == imageId, cancellationToken);

        return image is null ? null : ToDto(image);
    }

    public async Task<ImageFileResult?> GetImageFileAsync(Guid imageId, string? format, CancellationToken cancellationToken)
    {
        string relativePath;
        string extension;
        string? downloadName = null;

        if (string.IsNullOrWhiteSpace(format))
        {
            var image = await _context.Images
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == imageId, cancellationToken);

            if (image is null)
                return null;

            relativePath = image.Path;
            extension = image.Extension;
            downloadName = image.FileName;
        }
        else
        {
            var thumbnail = await _context.Thumbnails
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.ImageId == imageId && i.Format!.Name == format, cancellationToken);

            if (thumbnail is null)
                return null;

            relativePath = thumbnail.Path;
            extension = thumbnail.Extension;
        }

        var fullPath = FullPath(relativePath);

        if (!File.Exists(fullPath))
            return null;

        if (!ContentTypes.TryGetContentType($"file.{extension}", out var contentType))
            contentType = "application/octet-stream";

        return new ImageFileResult(fullPath, contentType, downloadName);
    }

    public async Task<ImageDto> UploadAsync(UploadRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var file = request.File;

        if (file is null || file.Length == 0)
            throw new ArgumentException("The file is empty.", nameof(request));

        if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Only image files are allowed.", nameof(request));

        var imageId = Guid.NewGuid();
        var imageDirectory = FullPath(imageId.ToString());
        Directory.CreateDirectory(imageDirectory);

        try
        {
            // Save the original file first so thumbnails_service can read it from the shared volume
            var tempRelativePath = $"{imageId}/original.tmp";
            var originalTempPath = FullPath(tempRelativePath);

            await using (var source = file.OpenReadStream())
            await using (var target = File.Create(originalTempPath))
                await source.CopyToAsync(target, cancellationToken);

            var probe = await _thumbnailClient.InspectAsync(originalTempPath, cancellationToken);

            if (probe.Width <= 0 || probe.Height <= 0)
                throw new ArgumentException("The image dimensions are invalid.", nameof(request));

            if (Math.Max(probe.Width, probe.Height) > MaxSidePixels)
                throw new ArgumentException($"The image's side is larger than {MaxSidePixels}px.", nameof(request));

            // Rename temp file to the proper extension now that we know it
            var relativePath = $"{imageId}/original.{probe.Extension}";
            var originalFullPath = FullPath(relativePath);
            File.Move(originalTempPath, originalFullPath, overwrite: true);

            var formats = await _context.ThumbnailFormats
                .AsNoTracking()
                .OrderBy(f => f.MaxSide)
                .ToListAsync(cancellationToken);

            if (formats.Count == 0)
                throw new InvalidOperationException("No thumbnail formats are configured.");

            var fileName = string.IsNullOrWhiteSpace(request.FileName) ? file.FileName : request.FileName;

            var image = new Image
            {
                Id = imageId,
                FileName = fileName,
                Extension = probe.Extension,
                Path = relativePath,
                Width = probe.Width,
                Height = probe.Height,
                SizeInBytes = file.Length,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var format in formats)
            {
                if (format.MaxSide <= 0)
                    throw new InvalidOperationException($"Thumbnail format '{format.Name}' has an invalid maximum size.");

                var thumbnailRelativePath = $"{imageId}/{format.Name}.webp";
                var thumbnailFullPath = FullPath(thumbnailRelativePath);

                var result = await _thumbnailClient.CreateAsync(
                    new CreateThumbnailRequest(originalFullPath, thumbnailFullPath, format.MaxSide),
                    cancellationToken);

                image.Thumbnails.Add(new Thumbnail
                {
                    Id = Guid.NewGuid(),
                    FormatId = format.Id,
                    Extension = result.Extension,
                    Path = thumbnailRelativePath,
                    Width = result.Width,
                    Height = result.Height,
                    SizeInBytes = result.SizeInBytes
                });
            }

            _context.Images.Add(image);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (Directory.Exists(imageDirectory))
                Directory.Delete(imageDirectory, recursive: true);

            throw;
        }

        return await GetImageAsync(imageId, cancellationToken)
            ?? throw new InvalidOperationException("The uploaded image could not be loaded.");
    }

    public async Task DeleteAsync(Guid imageId, CancellationToken cancellationToken)
    {
        var image = await _context.Images.FirstOrDefaultAsync(item => item.Id == imageId, cancellationToken);

        if (image is null)
            return;

        _context.Images.Remove(image);
        await _context.SaveChangesAsync(cancellationToken);

        var imageDirectory = FullPath(imageId.ToString());

        if (Directory.Exists(imageDirectory))
            Directory.Delete(imageDirectory, recursive: true);
    }

    private string FullPath(string relativePath) => Path.Combine(_root, relativePath);

    private static ImageDto ToDto(Image image, string? f = null) => new(
        image.Id,
        image.FileName,
        new ImageInfoDto(image.Extension, image.Width, image.Height, image.SizeInBytes),
        image.OwnerId,
        new DateTimeOffset(DateTime.SpecifyKind(image.CreatedAt, DateTimeKind.Utc)),
        image.Thumbnails
            .Where(t => f is null || t.Format!.Name == f)
            .OrderBy(t => t.Format!.MaxSide)
            .Select(t => new ThumbnailDto(
                t.Format!.Name,
                $"/api/images/{t.ImageId}/files/{t.Format.Name}",
                new ImageInfoDto(t.Extension, t.Width, t.Height, t.SizeInBytes)))
            .ToList());
}
