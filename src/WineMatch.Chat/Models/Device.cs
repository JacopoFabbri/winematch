namespace WineMatch.Chat.Models;

/// <summary>
/// A browser or phone of a user: it holds its own MLS keys and joins every chat of the user. The server keeps its
/// signature public key, so the other devices can check that the key packages and commits really come from it.
/// </summary>
public sealed record Device
{
    public required Guid DeviceId { get; init; }

    public required string UserId { get; init; }

    public required byte[] SignaturePublicKey { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset LastSeenAt { get; init; }

    public static Device Create(string userId, byte[] signaturePublicKey, DateTimeOffset now)
    {
        return new() { DeviceId = Guid.CreateVersion7(now), UserId = userId, SignaturePublicKey = signaturePublicKey, CreatedAt = now, LastSeenAt = now };
    }

    public DeviceView ToView()
    {
        return new DeviceView(DeviceId, UserId, SignaturePublicKey, CreatedAt, LastSeenAt);
    }
}
