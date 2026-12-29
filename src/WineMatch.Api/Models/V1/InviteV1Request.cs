namespace WineMatch.Api.Models.V1;

/// <summary>
/// <see cref="Via"/>: "Forward" (the event goes to the user's "Invitations received") or "Pool" (it is sent in a chat,
/// which opens as a temporary chat like a first message).
/// </summary>
public sealed record InviteV1Request(string? UserId, string? Via);
