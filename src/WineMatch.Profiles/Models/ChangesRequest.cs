namespace WineMatch.Profiles.Models;

/// <summary>Keyset cursor of the Discovery sync: the last (ChangedAt, UserId) read.</summary>
public sealed record ChangesRequest(DateTimeOffset AfterChangedAt, string AfterUserId, int Limit)
{
    public const int MaxLimit = 200;
    public const int DefaultLimit = 100;

    public static ChangesRequest Create(DateTimeOffset? afterChangedAt, string? afterUserId, int? limit)
    {
        return new ChangesRequest(
            afterChangedAt ?? DateTimeOffset.MinValue,
            afterUserId ?? string.Empty,
            Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit));
    }
}
