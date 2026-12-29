using System.ComponentModel.DataAnnotations;

namespace WineMatch.Profiles.Options;

/// <summary>The round that publishes the card count of every drink (at start, then every <see cref="Every"/>).</summary>
public sealed class DrinkCountOptions
{
    public const string SectionName = "DrinkCounts";

    public bool Enabled { get; set; } = true;

    [Range(typeof(TimeSpan), "00:05:00", "7.00:00:00")]
    public TimeSpan Every { get; set; } = TimeSpan.FromDays(1);
}
