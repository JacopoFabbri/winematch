using System.ComponentModel.DataAnnotations;

namespace WineMatch.Social.Options;

/// <summary>Service discovery addresses of the services Social reads.</summary>
public sealed class ServicesOptions
{
    public const string SectionName = "Services";

    [Required]
    public string Profiles { get; set; } = "https+http://profiles";

    [Required]
    public string Catalog { get; set; } = "https+http://catalog";
}
