using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories;
using WineMatch.Profiles.Repositories.IMPL;
using WineMatch.ServiceDefaults.Models;
using Testcontainers.PostgreSql;

namespace WineMatch.Profiles.Tests;

/// <summary>Real PostgreSQL with the real migrations. Skipped when Docker is not available.</summary>
public sealed class PostgresTasteCardRepositoryTests : IAsyncLifetime
{
    private const int RetryCount = 10;

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private PostgreSqlContainer? _postgres;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public async ValueTask InitializeAsync()
    {
        try
        {
            _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await _postgres.StartAsync(Ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _postgres = null;
            return;
        }

        await using var db = NewContext();
        await db.Database.MigrateAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }

    [Fact]
    public void Migrations_MatchTheModel()
    {
        using var db = new ProfilesDbContextDesignTimeFactory().CreateDbContext([]);

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task ConcurrentAddsAndMoves_KeepPositionsDense()
    {
        RequireDocker();
        const string userId = "user-concurrent";
        var drinks = Enumerable.Range(0, 8).Select(_ => Guid.NewGuid()).ToList();

        await Task.WhenAll(drinks.Select(d => AddAsync(userId, d)));
        await Task.WhenAll(drinks.Select((d, i) => MoveAsync(userId, d, drinks.Count - i)));

        await using var db = NewContext();
        var page = await new PostgresTasteCardRepository(db).ListAsync(userId, DrinkCategory.Wine, PageRequest.Create(1, 50), Ct);
        Assert.Equal(Enumerable.Range(1, drinks.Count), page.Items.Select(i => i.Position));
    }

    [Fact]
    public async Task Remove_DeletesVintages_AndClosesTheGap()
    {
        RequireDocker();
        const string userId = "user-remove";
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        await AddAsync(userId, first);
        await AddAsync(userId, second);
        await using var db = NewContext();
        var repository = new PostgresTasteCardRepository(db);
        Assert.True(await repository.SaveVintageAsync(Vintage.Create(userId, first, 2016, new TasteScore(90, null), Now), Ct));

        Assert.True(await repository.RemoveAsync(userId, first, Ct));

        var page = await repository.ListAsync(userId, DrinkCategory.Wine, PageRequest.Create(1, 50), Ct);
        var only = Assert.Single(page.Items);
        Assert.Equal((second, 1), (only.DrinkId, only.Position));
        Assert.Equal(0, await db.Vintages.CountAsync(v => v.UserId == userId, Ct));
    }

    [Fact]
    public async Task Vintage_Save_ReplacesTheScore()
    {
        RequireDocker();
        const string userId = "user-vintage";
        var drink = Guid.NewGuid();
        await AddAsync(userId, drink);
        await using var db = NewContext();
        var repository = new PostgresTasteCardRepository(db);

        await repository.SaveVintageAsync(Vintage.Create(userId, drink, 2016, new TasteScore(90, "a"), Now), Ct);
        await repository.SaveVintageAsync(Vintage.Create(userId, drink, 2016, new TasteScore(70, "b"), Now), Ct);

        var entry = await repository.GetAsync(userId, drink, Ct);
        Assert.Equal(new VintageView(2016, 70, "b"), Assert.Single(entry!.Vintages));
    }

    private async Task AddAsync(string userId, Guid drink)
    {
        await using var db = NewContext();
        var entry = TasteEntry.Create(userId, drink, DrinkCategory.Wine, new TasteScore(80, null), Now);
        Assert.NotNull(await new PostgresTasteCardRepository(db).AddAsync(entry, null, Ct));
    }

    private async Task MoveAsync(string userId, Guid drink, int position)
    {
        await using var db = NewContext();
        Assert.NotNull(await new PostgresTasteCardRepository(db).MoveAsync(userId, drink, position, Now, Ct));
    }

    private void RequireDocker()
    {
        Assert.SkipWhen(_postgres is null, "Docker is not available.");
    }

    /// <summary>Retries like the Aspire integration does in the service, so serialization failures are retried here too.</summary>
    private ProfilesDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ProfilesDbContext>()
            .UseNpgsql(_postgres!.GetConnectionString(), ConfigureNpgsql)
            .Options;
        return new ProfilesDbContext(options);
    }

    private static void ConfigureNpgsql(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder npgsql)
    {
        ProfilesDbContext.ConfigureNpgsql(npgsql);
        npgsql.EnableRetryOnFailure(RetryCount);
    }
}
