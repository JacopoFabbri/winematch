using System.ComponentModel.DataAnnotations;

namespace WineMatch.Api.Options;

/// <summary>Lifetime of the gateway session cookie (sliding).</summary>
public sealed class AuthSessionOptions
{
    public const string SectionName = "AuthSession";

    [Range(typeof(TimeSpan), "00:05:00", "30.00:00:00")]
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromDays(14);
}
