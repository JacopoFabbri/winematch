using Microsoft.Extensions.DependencyInjection;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Services.INT;
using WineMatch.Discovery.SubServices.IMPL;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Discovery.Tests;

public sealed class SyncTests : IClassFixture<DiscoveryFactory>
{
    private readonly DiscoveryFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public SyncTests(DiscoveryFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SyncChanges_ReadsEveryPage_AndResumesFromTheCursor()
    {
        var start = DateTimeOffset.UtcNow.AddYears(1);
        List<string> users = [];
        for (var i = 0; i < ProfileSourceSubService.ChangesPageSize + 5; i++)
        {
            var userId = Builders.NewUser();
            users.Add(userId);
            _factory.Profiles.Put(Builders.Snapshot(userId, changedAt: start.AddSeconds(i)));
        }

        var first = await SyncAsync();
        var second = await SyncAsync();

        Assert.True(first >= users.Count);
        Assert.Equal(0, second);
        foreach (var userId in users)
        {
            Assert.True(await _factory.Candidates.ExistsAsync(userId, Ct));
        }
    }

    [Fact]
    public async Task SyncUser_WithoutProfile_DeletesTheCandidate()
    {
        var userId = Builders.NewUser();
        _factory.Profiles.Put(Builders.Snapshot(userId));
        await SyncUserAsync(userId);
        Assert.True(await _factory.Candidates.ExistsAsync(userId, Ct));

        _factory.Profiles.Remove(userId);
        await SyncUserAsync(userId);

        Assert.False(await _factory.Candidates.ExistsAsync(userId, Ct));
    }

    [Fact]
    public async Task SyncUser_BuildsTheVectorWithTheCatalogAttributes()
    {
        var userId = Builders.NewUser();
        var drink = Guid.NewGuid();
        _factory.Catalog.Add(new DrinkAttributes(drink, DrinkCategory.Wine, "Barolo DOCG", "IT", "Piemonte"));
        _factory.Profiles.Put(Builders.Snapshot(userId, drinks: [drink]));

        await SyncUserAsync(userId);

        var candidate = await _factory.Candidates.GetAsync(userId, Ct);
        Assert.Contains("s:barolo docg", candidate!.FeatureKeys);
        Assert.Contains("r:it/piemonte", candidate.FeatureKeys);
        Assert.Equal(1, candidate.DrinkCount);
    }

    private async Task<int> SyncAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICandidateSyncService>().SyncChangesAsync(Ct);
    }

    private async Task SyncUserAsync(string userId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICandidateSyncService>().SyncUserAsync(userId, Ct);
    }
}
