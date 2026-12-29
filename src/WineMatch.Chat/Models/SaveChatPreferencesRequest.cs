namespace WineMatch.Chat.Models;

public sealed record SaveChatPreferencesRequest(bool? ReadReceipts, bool? TypingIndicators);
