using System.ComponentModel.DataAnnotations;

namespace WineMatch.Notifications.Options;

/// <summary>Service discovery addresses of the services Notifications reads.</summary>
public sealed class ServicesOptions
{
    public const string SectionName = "Services";

    [Required]
    public string Profiles { get; set; } = "https+http://profiles";
}
