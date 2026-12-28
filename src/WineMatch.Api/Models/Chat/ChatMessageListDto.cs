namespace WineMatch.Api.Models.Chat;

public sealed record ChatMessageListDto(IReadOnlyList<ChatMessageDto> Items, bool HasMore);
