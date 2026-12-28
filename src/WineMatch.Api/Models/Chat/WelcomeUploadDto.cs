namespace WineMatch.Api.Models.Chat;

public sealed record WelcomeUploadDto(Guid DeviceId, Guid KeyPackageId, byte[]? Data);
