namespace WineMatch.Profiles.Models;

/// <summary>
/// A user blocking another. While it exists the two cannot see each other's profile, follow each other, meet in the
/// pool, write in chat or invite each other (the gateway enforces it with <see cref="BlockedIds"/>).
/// </summary>
public sealed record Block
{
    public required string BlockerId { get; init; }

    public required string BlockedId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static Block Create(string blockerId, string blockedId, DateTimeOffset now)
    {
        return new() { BlockerId = blockerId, BlockedId = blockedId, CreatedAt = now };
    }
}
