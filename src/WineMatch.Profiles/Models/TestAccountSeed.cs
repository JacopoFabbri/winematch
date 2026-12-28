namespace WineMatch.Profiles.Models;

/// <summary>One account of Seed/test-accounts.json.</summary>
public sealed record TestAccountSeed(string Key, ProfileDraft Profile, IReadOnlyList<TestEntrySeed> Entries);
