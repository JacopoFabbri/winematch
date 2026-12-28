namespace WineMatch.Discovery.Models;

/// <summary>A like to a taste card. It can be taken back; a like in both directions creates nothing.</summary>
public sealed record TasteLike
{
    public required string FromUserId { get; init; }

    public required string ToUserId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static TasteLike Create(string fromUserId, string toUserId, DateTimeOffset now)
    {
        return new() { FromUserId = fromUserId, ToUserId = toUserId, CreatedAt = now };
    }

    public ReceivedLike ToReceived()
    {
        return new ReceivedLike(FromUserId, CreatedAt);
    }
}
