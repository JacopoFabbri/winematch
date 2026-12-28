namespace WineMatch.Api.Models.V1;

public sealed record KeyPackageV1Upload(Guid Id, byte[]? Data, bool IsLastResort);
