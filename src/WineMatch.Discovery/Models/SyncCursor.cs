namespace WineMatch.Discovery.Models;

/// <summary>Where the periodic sync stopped reading the changes of Profiles: the last (ChangedAt, UserId).</summary>
public sealed record SyncCursor
{
    public const string ProfilesName = "profiles";
    public const int NameMaxLength = 32;

    public required string Name { get; init; }

    public required DateTimeOffset ChangedAt { get; init; }

    public required string UserId { get; init; }

    public static SyncCursor Start(string name)
    {
        return new() { Name = name, ChangedAt = DateTimeOffset.MinValue, UserId = string.Empty };
    }

    public SyncCursor After(ProfileSnapshot snapshot)
    {
        return this with { ChangedAt = snapshot.ChangedAt, UserId = snapshot.UserId };
    }
}
