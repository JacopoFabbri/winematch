using WineMatch.ServiceDefaults.Models;
using Microsoft.EntityFrameworkCore;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories;
using WineMatch.Catalog.Repositories.IMPL;
using WineMatch.Catalog.SubServices.IMPL;
using Testcontainers.PostgreSql;

namespace WineMatch.Catalog.Tests;

/// <summary>Real PostgreSQL with the real migrations. Skipped when Docker is not available.</summary>
public sealed class PostgresDrinkRepositoryTests : IAsyncLifetime
{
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
        using var db = new CatalogDbContextDesignTimeFactory().CreateDbContext([]);

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public void SearchQuery_UsesTheTrigramOperators()
    {
        using var db = new CatalogDbContextDesignTimeFactory().CreateDbContext([]);

        var sql = new PostgresDrinkRepository(db).SearchQuery("barolo", DrinkCategory.Wine).ToQueryString();

        Assert.Contains("LIKE", sql, StringComparison.Ordinal);
        Assert.Contains(" <% ", sql, StringComparison.Ordinal);
        Assert.Contains("word_similarity(", sql, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Seed_IsIdempotent_AndSearchToleratesAccentsAndTypos()
    {
        RequireDocker();
        await using var db = NewContext();
        var seed = new CatalogSeedSubService(new PostgresDrinkRepository(db));

        var first = await seed.SeedAsync(Now, Ct);
        var second = await seed.SeedAsync(Now, Ct);

        Assert.True(first > 0);
        Assert.Equal(0, second);

        var repository = new PostgresDrinkRepository(db);
        var accents = await repository.SearchApprovedAsync(SearchText.From("Chateau margaux").Value, null, PageRequest.Create(1, 5), Ct);
        var typo = await repository.SearchApprovedAsync(SearchText.From("Sasicaia").Value, DrinkCategory.Wine, PageRequest.Create(1, 5), Ct);
        Assert.Equal("Château Margaux", accents.Items[0].Name);
        Assert.Equal("Sassicaia", typo.Items[0].Name);
    }

    [Fact]
    public async Task LabelText_FindsTheSeededDrink_EvenWithAnOcrMistake()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresDrinkRepository(db);
        await new CatalogSeedSubService(repository).SeedAsync(Now, Ct);
        var label = new LabelTextSubService().Parse("TENUTA SAN GUIDO\nSASSICAJA\nBolgheri D.O.C. 2018\n14% vol", Now);
        var matches = new LabelMatchSubService(repository);

        var ranked = matches.Rank(label, await matches.FindCandidatesAsync(label, null, Ct), 5);

        Assert.Equal("Sassicaia", ranked[0].Drink.Name);
    }

    [Fact]
    public async Task Review_TwoConcurrentAdmins_OnlyOneWins()
    {
        RequireDocker();
        await using var setup = NewContext();
        var draft = new DrinkDraft(DrinkCategory.Beer, "Birra proposta", null, "IPA", "IT", null, 6m);
        var drink = await new PostgresDrinkRepository(setup).AddAsync(Drink.Proposed(Guid.NewGuid(), draft, "user-1", Now), Ct);

        await using var a = NewContext();
        await using var b = NewContext();
        var results = await Task.WhenAll(
            new PostgresDrinkRepository(a).TryReviewAsync(drink.Id, DrinkStatus.Approved, Now, Ct),
            new PostgresDrinkRepository(b).TryReviewAsync(drink.Id, DrinkStatus.Rejected, Now, Ct));

        Assert.Single(results, true);
    }

    [Fact]
    public async Task Add_SameIdTwice_ReturnsTheStoredDrink()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresDrinkRepository(db);
        var draft = new DrinkDraft(DrinkCategory.Amaro, "Amaro uno", null, null, null, null, null);
        var id = Guid.NewGuid();

        await repository.AddAsync(Drink.Proposed(id, draft, "user-1", Now), Ct);
        var again = await new PostgresDrinkRepository(NewContext()).AddAsync(Drink.Proposed(id, draft with { Name = "Amaro due" }, "user-1", Now), Ct);

        Assert.Equal("Amaro uno", again.Name);
    }

    private void RequireDocker()
    {
        Assert.SkipWhen(_postgres is null, "Docker is not available.");
    }

    private CatalogDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(_postgres!.GetConnectionString(), CatalogDbContext.ConfigureNpgsql)
            .Options;
        return new CatalogDbContext(options);
    }
}
