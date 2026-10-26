namespace images_service.Services;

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

    public ImageProbe Inspect(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        try
        {
            using var image = VipsImage.NewFromStream(stream);

            var loader = (string)image.Get("vips-loader");

            var extension = LoaderExtensions
                .FirstOrDefault(pair => loader.StartsWith(pair.Key, StringComparison.Ordinal))
                .Value;

            if (extension is null)
                throw new ArgumentException("Unsupported image format.");

            using var oriented = image.Autorot();

            return new ImageProbe(extension, oriented.Width, oriented.Height);
        }
        catch (NetVips.VipsException)
        {
            throw new ArgumentException("The file is not a valid image.");
        }
    }

    public Task<ThumbnailResult> CreateAsync(string sourceFullPath, string targetFullPath, int maxSide, CancellationToken cancellationToken) =>
        Task.Run(() =>
        {
            using var thumbnail = VipsImage.Thumbnail(sourceFullPath, maxSide, height: maxSide, size: NetVips.Enums.Size.Down);

            thumbnail.Webpsave(targetFullPath, q: Quality, keep: NetVips.Enums.ForeignKeep.None);

            return new ThumbnailResult("webp", thumbnail.Width, thumbnail.Height, new FileInfo(targetFullPath).Length);
        }, cancellationToken);
}
