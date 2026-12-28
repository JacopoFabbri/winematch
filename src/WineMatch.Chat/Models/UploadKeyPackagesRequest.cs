namespace WineMatch.Chat.Models;

public sealed record UploadKeyPackagesRequest(IReadOnlyList<KeyPackageUpload>? KeyPackages);
