using System.ComponentModel.DataAnnotations;

namespace WineMatch.Discovery.Options;

/// <summary>Service discovery addresses of the services Discovery reads.</summary>
public sealed class ServicesOptions
{
    public const string SectionName = "Services";

    [Required]
    public string Profiles { get; set; } = "https+http://profiles";

    [Required]
    public string Catalog { get; set; } = "https+http://catalog";
}
