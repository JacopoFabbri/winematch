namespace WineMatch.Api.Models.Chat;

public sealed record ConversationPageDto(IReadOnlyList<ConversationDto> Items, int Page, int PageSize, int Total);
