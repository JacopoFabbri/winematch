using System.ComponentModel.DataAnnotations;

namespace WineMatch.Profiles.Options;

public sealed class CatalogClientOptions
{
    public const string SectionName = "Services:Catalog";

    /// <summary>Service discovery address of the Catalog service.</summary>
    [Required]
    public string BaseUrl { get; set; } = "https+http://catalog";
}
