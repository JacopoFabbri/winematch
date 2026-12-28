namespace WineMatch.Chat.Models;

/// <summary>A chat with the devices of its participants: the MLS group must contain exactly these devices.</summary>
public sealed record ConversationDetail(ConversationView Conversation, IReadOnlyList<DeviceView> Devices);
