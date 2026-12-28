namespace WineMatch.Chat.Models;

/// <summary>The id is chosen by the device, which keeps the private part under the same id.</summary>
public sealed record KeyPackageUpload(Guid Id, byte[]? Data, bool IsLastResort);
