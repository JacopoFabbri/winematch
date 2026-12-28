namespace WineMatch.Profiles.Models;

/// <summary>What the seed added: zero everywhere when the test accounts were already loaded.</summary>
public sealed record TestAccountsResult(int Profiles, int Entries, int Vintages);
