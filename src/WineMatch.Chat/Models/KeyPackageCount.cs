namespace WineMatch.Chat.Models;

/// <summary>Unused single-use packages of a device, and whether it has a last-resort one.</summary>
public sealed record KeyPackageCount(int Available, bool HasLastResort);
