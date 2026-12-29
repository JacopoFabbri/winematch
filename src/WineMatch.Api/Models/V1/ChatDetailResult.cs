namespace WineMatch.Api.Models.V1;

/// <summary>
/// The chat and the devices of its participants, whose keys the client checks against the MLS credentials, and the
/// events sent in it (outside the encrypted messages).
/// </summary>
public sealed record ChatDetailResult(ChatResult Chat, IReadOnlyList<ChatDeviceResult> Devices, IReadOnlyList<ChatEventResult> Events);
