namespace WineMatch.Api.Models.V1;

public sealed record ClaimKeyPackagesV1Request(IReadOnlyList<Guid>? DeviceIds);
