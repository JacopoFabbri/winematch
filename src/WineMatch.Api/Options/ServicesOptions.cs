using System.ComponentModel.DataAnnotations;

namespace WineMatch.Api.Options;

/// <summary>Service discovery addresses of the internal services.</summary>
public sealed class ServicesOptions
{
    public const string SectionName = "Services";

    [Required]
    public string Catalog { get; set; } = "https+http://catalog";

    [Required]
    public string Profiles { get; set; } = "https+http://profiles";

    [Required]
    public string Discovery { get; set; } = "https+http://discovery";

    [Required]
    public string Chat { get; set; } = "https+http://chat";

    [Required]
    public string Notifications { get; set; } = "https+http://notifications";

    [Required]
    public string Social { get; set; } = "https+http://social";

    [Required]
    public string Events { get; set; } = "https+http://events";
}
