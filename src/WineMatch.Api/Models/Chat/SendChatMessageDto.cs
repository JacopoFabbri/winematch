namespace WineMatch.Api.Models.Chat;

public sealed record SendChatMessageDto(Guid DeviceId, string? Kind, long Epoch, byte[]? Data, IReadOnlyList<WelcomeUploadDto>? Welcomes);
