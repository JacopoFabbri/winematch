using System.ComponentModel.DataAnnotations;

namespace WineMatch.Chat.Options;

/// <summary>Service discovery addresses of the services Chat reads.</summary>
public sealed class ServicesOptions
{
    public const string SectionName = "Services";

    [Required]
    public string Profiles { get; set; } = "https+http://profiles";
}
