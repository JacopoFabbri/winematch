namespace WineMatch.Chat.Models;

public sealed record ClaimKeyPackagesRequest(IReadOnlyList<Guid>? DeviceIds);
