namespace WineMatch.Api.Models.Chat;

public sealed record ConversationDetailDto(ConversationDto Conversation, IReadOnlyList<ChatDeviceDto> Devices, IReadOnlyList<ConversationEventDto>? Events = null);
