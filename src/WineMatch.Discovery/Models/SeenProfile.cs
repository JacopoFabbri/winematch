namespace WineMatch.Discovery.Models;

/// <summary>A card the viewer went past (or liked): it never comes back in their pool.</summary>
public sealed record SeenProfile
{
    public required string ViewerId { get; init; }

    public required string SeenUserId { get; init; }

    public required DateTimeOffset SeenAt { get; init; }

    public static SeenProfile Create(string viewerId, string seenUserId, DateTimeOffset now)
    {
        return new() { ViewerId = viewerId, SeenUserId = seenUserId, SeenAt = now };
    }
}
