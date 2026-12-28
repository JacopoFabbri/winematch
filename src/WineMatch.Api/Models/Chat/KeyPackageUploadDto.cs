namespace WineMatch.Api.Models.Chat;

public sealed record KeyPackageUploadDto(Guid Id, byte[]? Data, bool IsLastResort);
