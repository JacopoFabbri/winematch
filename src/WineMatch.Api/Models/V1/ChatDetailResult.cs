namespace WineMatch.Api.Models.V1;

/// <summary>The chat and the devices of its participants, whose keys the client checks against the MLS credentials.</summary>
public sealed record ChatDetailResult(ChatResult Chat, IReadOnlyList<ChatDeviceResult> Devices);
