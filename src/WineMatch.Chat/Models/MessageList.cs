namespace WineMatch.Chat.Models;

public sealed record MessageList(IReadOnlyList<MessageView> Items, bool HasMore);
