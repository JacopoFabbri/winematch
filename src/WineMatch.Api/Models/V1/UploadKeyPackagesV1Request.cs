namespace WineMatch.Api.Models.V1;

public sealed record UploadKeyPackagesV1Request(IReadOnlyList<KeyPackageV1Upload>? KeyPackages);
