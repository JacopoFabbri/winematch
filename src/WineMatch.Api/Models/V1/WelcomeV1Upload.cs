namespace WineMatch.Api.Models.V1;

public sealed record WelcomeV1Upload(Guid DeviceId, Guid KeyPackageId, byte[]? Data);
