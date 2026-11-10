namespace thumbnails_service.Services;

using shared_library.Requests;
using shared_library.Responses;
using VipsImage = NetVips.Image;

public sealed class ThumbnailService : IThumbnailService
{
    private const int Quality = 80;

    private static readonly Dictionary<string, string> LoaderExtensions = new()
    {
        ["jpegload"] = "jpg",
        ["pngload"] = "png",
        ["webpload"] = "webp",
        ["gifload"] = "gif"
    };

    public ImageProbe Inspect(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Image file not found at path '{fullPath}'.", fullPath);

        Console.WriteLine($"[ThumbnailService] Inspecting file at '{fullPath}'...");

        try
        {
            using var stream = File.OpenRead(fullPath);
            using var image = VipsImage.NewFromStream(stream);

            var loader = (string)image.Get("vips-loader");

            var extension = LoaderExtensions
                .FirstOrDefault(pair => loader.StartsWith(pair.Key, StringComparison.Ordinal))
                .Value;

            if (extension is null)
                throw new ArgumentException("Unsupported image format.");

            using var oriented = image.Autorot();

            var probe = new ImageProbe(extension, oriented.Width, oriented.Height);
            Console.WriteLine($"[ThumbnailService] Inspected successfully: format={extension}, {oriented.Width}x{oriented.Height}");
            return probe;
        }
        catch (NetVips.VipsException ex)
        {
            Console.Error.WriteLine($"[ThumbnailService] NetVips error: {ex}");
            throw new ArgumentException("The file is not a valid image.", ex);
        }
    }

    public Task<ImageInfoDto> CreateAsync(CreateThumbnailRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return Task.Run(() =>
        {
            if (!File.Exists(request.SourceFullPath))
                throw new FileNotFoundException($"Source image file not found at path '{request.SourceFullPath}'.", request.SourceFullPath);

            Console.WriteLine($"[ThumbnailService] Creating thumbnail: source='{request.SourceFullPath}', target='{request.TargetFullPath}', maxSide={request.MaxSide}...");

            var targetDirectory = Path.GetDirectoryName(request.TargetFullPath);
            if (!string.IsNullOrEmpty(targetDirectory) && !Directory.Exists(targetDirectory))
            {
                Directory.CreateDirectory(targetDirectory);
            }

            using var thumbnail = VipsImage.Thumbnail(
                request.SourceFullPath, 
                request.MaxSide, 
                height: request.MaxSide, 
                size: NetVips.Enums.Size.Down);

            thumbnail.Webpsave(request.TargetFullPath, q: Quality, keep: NetVips.Enums.ForeignKeep.None);

            var info = new ImageInfoDto(
                "webp", 
                thumbnail.Width, 
                thumbnail.Height, 
                new FileInfo(request.TargetFullPath).Length);

            Console.WriteLine($"[ThumbnailService] Thumbnail created: {thumbnail.Width}x{thumbnail.Height}, size={info.SizeInBytes} bytes");
            return info;
        });
    }
}
