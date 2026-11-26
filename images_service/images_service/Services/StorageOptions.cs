using System.ComponentModel.DataAnnotations;

namespace images_service.Services;

public sealed class StorageOptions
{
    public const string Section = "Storage";

    [Required]
    public string Root { get; set; } = string.Empty;
}
