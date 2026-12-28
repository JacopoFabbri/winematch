namespace WineMatch.Chat.Models;

/// <summary>
/// An MLS message from a device. <c>Epoch</c> is the epoch of the group it was created in: a commit for an older
/// epoch than the chat's is refused, so concurrent commits never fork the group.
/// </summary>
public sealed record SendMessageRequest(Guid DeviceId, string? Kind, long Epoch, byte[]? Data, IReadOnlyList<WelcomeUpload>? Welcomes);
