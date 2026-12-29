using System.ComponentModel.DataAnnotations;
using WineMatch.Api.Models.AgeVerification;

namespace WineMatch.Api.Options;

public sealed class AgeVerificationOptions
{
    public const string SectionName = "AgeVerification";

    public AgeCheckProvider Provider { get; set; } = AgeCheckProvider.None;

    /// <summary>How long the user has to finish the check at the provider.</summary>
    [Range(typeof(TimeSpan), "00:05:00", "1.00:00:00")]
    public TimeSpan StateLifetime { get; set; } = TimeSpan.FromMinutes(30);
}
