namespace WineMatch.Chat.Models;

public sealed record ConversationPage(IReadOnlyList<ConversationView> Items, int Page, int PageSize, int Total);
