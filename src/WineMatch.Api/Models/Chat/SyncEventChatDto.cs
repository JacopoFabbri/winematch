namespace WineMatch.Api.Models.Chat;

public sealed record SyncEventChatDto(string OrganizerId, string Title, bool Open, bool Create, IReadOnlyList<string> UserIds);
