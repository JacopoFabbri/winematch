using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

/// <summary>Profiles and cards of the test accounts (Seed/test-accounts.json).</summary>
public interface ITestAccountSeedSubService
{
    /// <summary>
    /// Adds what is missing and never changes what is there: a test account edited by hand keeps its edits.
    /// </summary>
    Task<TestAccountsResult> SeedAsync(TestAccountsRequest accounts, DateTimeOffset now, CancellationToken ct);
}
