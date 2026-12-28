namespace WineMatch.Api.Models.V1;

public sealed record SendChatMessageV1Request(Guid DeviceId, string? Kind, long Epoch, byte[]? Data, IReadOnlyList<WelcomeV1Upload>? Welcomes);
