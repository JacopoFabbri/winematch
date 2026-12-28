using WineMatch.Profiles.Models;
using WineMatch.Profiles.SubServices.IMPL;

namespace WineMatch.Profiles.Tests;

public sealed class SeedTests
{
    [Fact]
    public async Task TestAccounts_AreValidProfiles_WithValidScores()
    {
        var seed = await TestAccountSeedSubService.ReadAsync(TestContext.Current.CancellationToken);
        var profiles = new ProfileDraftSubService();
        var scores = new TasteScoreSubService();
        var today = new DateOnly(2026, 12, 28);

        Assert.Equal([TestAccountSeedSubService.ProvaKey, TestAccountSeedSubService.Prova2Key], seed.Select(s => s.Key));
        foreach (var account in seed)
        {
            var p = account.Profile;
            profiles.Validate(new SaveProfileRequest(p.DisplayName, p.BirthDate, p.Gender, p.City, p.Bio), today);
            Assert.Equal(account.Entries.Count, account.Entries.Select(e => e.DrinkId).Distinct().Count());
            foreach (var entry in account.Entries)
            {
                scores.Validate(entry.Score, entry.Note);
            }
        }
    }
}
