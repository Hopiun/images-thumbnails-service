namespace images_service;

using images_service.Data;
using images_service.Data.Entities;

public static class SeedData
{
    private static readonly List<ThumbnailFormat> InitialFormats = new List<ThumbnailFormat>
    {
        new ThumbnailFormat { Name = "small", MaxSide = 200 },
        new ThumbnailFormat { Name = "medium", MaxSide = 600 },
        new ThumbnailFormat { Name = "large", MaxSide = 1600 }
    };

    public static void SeedThumbnailFormats(AppDbContext context)
    {
        context.Database.EnsureCreated();

        if (!context.ThumbnailFormats.Any())
        {
            context.ThumbnailFormats.AddRange(InitialFormats);

            context.SaveChanges();
        }
    }
}
