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
        var accents = await repository.SearchListedAsync(SearchText.From("Chateau margaux").Value, null, PageRequest.Create(1, 5), Ct);
        var typo = await repository.SearchListedAsync(SearchText.From("Sasicaia").Value, DrinkCategory.Wine, PageRequest.Create(1, 5), Ct);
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

    [Fact]
    public async Task ListedQuery_AgreesWithIsListed()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresDrinkRepository(db);
        var tag = Guid.NewGuid().ToString("N")[..8];
        var complete = Imported("off:a" + tag, "Listata " + tag, "Produttore");
        var drinks = new List<Drink>
        {
            complete with { ImageState = LabelImageState.Stored, ImageId = Guid.NewGuid() },
            Imported("off:b" + tag, "Senza foto " + tag, "Produttore"),
            Imported("off:c" + tag, "Senza produttore " + tag, null) with { ImageState = LabelImageState.Stored, ImageId = Guid.NewGuid() },
            Drink.Proposed(Guid.NewGuid(), new DrinkDraft(DrinkCategory.Beer, "Proposta " + tag, "Produttore", null, null, null, null), "user-1", Now) with { ImageState = LabelImageState.Stored, ImageId = Guid.NewGuid() },
        };
        foreach (var drink in drinks)
        {
            await repository.AddAsync(drink, Ct);
        }

        var found = await repository.SearchListedAsync(tag, null, PageRequest.Create(1, 50), Ct);

        Assert.Equal(drinks.Where(d => d.IsListed).Select(d => d.Id).Order(), found.Items.Select(d => d.Id).Order());
        Assert.True(Assert.Single(found.Items).Listed);
    }

    [Fact]
    public async Task AddImported_SkipsKnownIdsAndNames_RejectedIncluded()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresDrinkRepository(db);
        var tag = Guid.NewGuid().ToString("N")[..8];
        var first = Imported("off:1" + tag, "Birra " + tag, "Birrificio");
        Assert.Equal(1, await repository.AddImportedAsync([first], Ct));
        await repository.TryReviewAsync(first.Id, DrinkStatus.Rejected, Now, Ct);

        var inserted = await repository.AddImportedAsync(
        [
            Imported("off:1" + tag, "Altro nome " + tag, "Altro"),
            Imported("wd:Q" + tag, "BIRRA " + tag, "Birrificio"),
            Imported("off:2" + tag, "Nuova " + tag, "Birrificio"),
            Imported("off:3" + tag, "Nuova " + tag, "Birrificio"),
        ], Ct);

        Assert.Equal(1, inserted);
    }

    [Fact]
    public async Task LabelImage_QueueFailuresAndReplacement()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresDrinkRepository(db);
        var drink = Imported("off:img" + Guid.NewGuid().ToString("N")[..8], "Foto " + Guid.NewGuid().ToString("N")[..8], "Produttore");
        await repository.AddImportedAsync([drink], Ct);

        Assert.Contains(await repository.ListPendingImagesAsync(50, Ct), d => d.Id == drink.Id);
        for (var i = 0; i < Drink.MaxImageAttempts; i++)
        {
            await repository.RecordImageFailureAsync(drink.Id, Ct);
        }

        Assert.Equal(LabelImageState.Failed, (await repository.GetAsync(drink.Id, Ct))!.ImageState);
        Assert.DoesNotContain(await repository.ListPendingImagesAsync(50, Ct), d => d.Id == drink.Id);
        Assert.True(await repository.CountFailedImagesAsync(Ct) >= 1);

        Assert.True(await repository.RequeueFailedImagesAsync(Ct) >= 1);
        var requeued = await repository.GetAsync(drink.Id, Ct);
        Assert.Equal(LabelImageState.Pending, requeued!.ImageState);
        Assert.Equal(0, requeued.ImageAttempts);
        Assert.Contains(await repository.ListPendingImagesAsync(50, Ct), d => d.Id == drink.Id);

        var first = Guid.NewGuid();
        Assert.Null((await repository.SetImageAsync(drink.Id, first, false, Ct))!.PreviousImageId);
        var change = await repository.SetImageAsync(drink.Id, Guid.NewGuid(), true, Ct);
        var stored = await repository.GetAsync(drink.Id, Ct);

        Assert.Equal(first, change!.PreviousImageId);
        Assert.Equal(LabelImageState.Stored, stored!.ImageState);
        Assert.Null(stored.ImageCredit);
        Assert.Null(await repository.SetImageAsync(Guid.NewGuid(), Guid.NewGuid(), false, Ct));
    }

    [Fact]
    public async Task Correct_WritesTheFields_OnlyWhilePending_AndNotTheCategoryOfAUsedDrink()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresDrinkRepository(db);
        var tag = Guid.NewGuid().ToString("N")[..8];
        var drink = Imported("off:cor" + tag, "rumorosa " + tag, "Produttore");
        await repository.AddImportedAsync([drink], Ct);
        var other = drink.Category == DrinkCategory.Wine ? DrinkCategory.Beer : DrinkCategory.Wine;
        var draft = new DrinkDraft(other, "Pulita " + tag, null, null, "IT", null, null);

        Assert.True(await repository.TryCorrectAsync(drink.Corrected(draft), Ct));
        var stored = (await repository.GetAsync(drink.Id, Ct))!;
        Assert.Equal((other, "Pulita " + tag, null, "IT", drink.Name), (stored.Category, stored.Name, stored.Producer, stored.Country, stored.ImportedName));
        Assert.Equal(Drink.DedupKeyOf("Pulita " + tag, null), stored.DedupKey);

        await repository.SetUseCountAsync(drink.Id, posts: true, 1, Now, Ct);
        Assert.False(await repository.TryCorrectAsync(stored.Corrected(draft with { Category = drink.Category }), Ct));
        Assert.True(await repository.TryCorrectAsync(stored.Corrected(draft with { Name = "Altra " + tag }), Ct));
        await repository.TryReviewAsync(drink.Id, DrinkStatus.Approved, Now, Ct);
        Assert.False(await repository.TryCorrectAsync(stored, Ct));
    }

    [Fact]
    public async Task Seed_SkipsADrinkAnImportAlreadyBrought()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresDrinkRepository(db);
        var tag = Guid.NewGuid().ToString("N")[..8];
        var imported = Imported("off:seed" + tag, "AMARO " + tag, "Casa");
        await repository.AddImportedAsync([imported], Ct);
        var same = Drink.FromSeed(new SeedDrink(Guid.NewGuid(), imported.Category, "Amaro " + tag, "Casa", "Amaro", "IT", null, null), Now);
        var fresh = Drink.FromSeed(new SeedDrink(Guid.NewGuid(), imported.Category, "Altro " + tag, "Casa", "Amaro", "IT", null, null), Now);

        Assert.Equal(1, await repository.AddMissingAsync([same, fresh], Ct));
        Assert.Null(await repository.GetAsync(same.Id, Ct));
    }

    [Fact]
    public async Task RemoveSource_StopsIt_AndDeletesOnlyItsUnusedDrinksAndPhotos()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresDrinkRepository(db);
        var tag = Guid.NewGuid().ToString("N")[..8];
        var unused = Imported("off:r1" + tag, "Non usata " + tag, "P");
        var used = Imported("off:r2" + tag, "Usata " + tag, "P");
        var ownPhoto = Imported("off:r3" + tag, "Foto propria " + tag, "P");
        var queued = Imported("off:r4" + tag, "In coda " + tag, "P");
        var candidate = new ImportCandidate(DrinkSource.Wikidata, "wd:r5" + tag, DrinkCategory.Wine, "Altra fonte " + tag, "P", null, null, null, null, null, null);
        var otherSource = Drink.Imported(Guid.NewGuid(), candidate, Now);
        await repository.AddImportedAsync([unused, used, ownPhoto, queued, otherSource], Ct);
        var images = new[] { unused, used, ownPhoto }.ToDictionary(d => d.Id, _ => Guid.NewGuid());
        await repository.SetImageAsync(unused.Id, images[unused.Id], false, Ct);
        await repository.SetImageAsync(used.Id, images[used.Id], false, Ct);
        await repository.SetImageAsync(ownPhoto.Id, images[ownPhoto.Id], true, Ct);
        await repository.SetUseCountAsync(used.Id, posts: false, 1, Now, Ct);
        await repository.SetUseCountAsync(ownPhoto.Id, posts: true, 1, Now, Ct);
        await repository.SaveImportRunAsync(ImportRun.Started(DrinkSource.OpenFoodFacts, Now), Ct);

        await repository.StopSourceAsync(DrinkSource.OpenFoodFacts, Now, Ct);
        // A download that was running when the source stopped, and an import that ends later.
        Assert.Null(await repository.SetImageAsync(queued.Id, Guid.NewGuid(), false, Ct));
        await repository.SaveImportRunAsync(ImportRun.Started(DrinkSource.OpenFoodFacts, Now).Finished(new ImportResult(1, 1), Now), Ct);
        Assert.Equal(Now, (await repository.GetImportRunAsync(DrinkSource.OpenFoodFacts, Ct))!.StoppedAt);

        var listed = await repository.ListSourceImagesAsync(DrinkSource.OpenFoodFacts, 200, Ct);
        Assert.Equal(new[] { images[unused.Id], images[used.Id] }.Order(), listed.Select(i => i.ImageId).Order());
        await repository.ClearSourceImagesAsync(DrinkSource.OpenFoodFacts, [.. listed.Select(i => i.ImageId)], Ct);
        var removal = await repository.DeleteUnusedAsync(DrinkSource.OpenFoodFacts, Ct);

        Assert.Equal(new SourceRemoval(2, 2), removal);
        Assert.Null(await repository.GetAsync(unused.Id, Ct));
        Assert.Null(await repository.GetAsync(queued.Id, Ct));
        var kept = (await repository.GetAsync(used.Id, Ct))!;
        Assert.Equal((LabelImageState.None, null, null), (kept.ImageState, kept.ImageId, kept.ImageCredit));
        Assert.Equal(images[ownPhoto.Id], (await repository.GetAsync(ownPhoto.Id, Ct))!.ImageId);
        Assert.NotNull(await repository.GetAsync(otherSource.Id, Ct));
        Assert.Equal(new SourceRemoval(0, 2), await repository.DeleteUnusedAsync(DrinkSource.OpenFoodFacts, Ct));
    }

    [Fact]
    public async Task ImportRun_IsSavedAndReplaced()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresDrinkRepository(db);
        var run = ImportRun.Started(DrinkSource.Wikidata, Now);

        await repository.SaveImportRunAsync(run, Ct);
        await repository.SaveImportRunAsync(run.Finished(new ImportResult(12, 7), Now.AddMinutes(5)), Ct);
        var saved = await new PostgresDrinkRepository(NewContext()).GetImportRunAsync(DrinkSource.Wikidata, Ct);

        Assert.Equal(7, saved!.Inserted);
        Assert.Equal(Now.AddMinutes(5), saved.FinishedAt);
    }

    [Fact]
    public async Task Search_ContainingFirst_ThenUseInWineMatch_ThenExternalPopularity()
    {
        RequireDocker();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var quiet = Approved("off:q" + tag, "Zeta " + tag, externalPopularity: null);
        var known = Approved("off:k" + tag, "Beta " + tag, externalPopularity: 500);
        var used = Approved("off:u" + tag, "Alfa " + tag, externalPopularity: 3);
        await using (var db = NewContext())
        {
            db.Drinks.AddRange(quiet, known, used);
            await db.SaveChangesAsync(Ct);
        }

        var repository = new PostgresDrinkRepository(NewContext());
        Assert.True(await repository.SetUseCountAsync(used.Id, posts: false, 2, Now, Ct));
        Assert.True(await repository.SetUseCountAsync(used.Id, posts: true, 1, Now, Ct));
        // An older count arriving late does not win over the newer one.
        Assert.False(await repository.SetUseCountAsync(used.Id, posts: false, 9, Now.AddMinutes(-1), Ct));

        var page = await new PostgresDrinkRepository(NewContext()).SearchListedAsync(SearchText.From(tag).Value, null, PageRequest.Create(1, 10), Ct);

        Assert.Equal([used.Id, known.Id, quiet.Id], page.Items.Select(IdOf));
        Assert.Equal(3, (await new PostgresDrinkRepository(NewContext()).GetAsync(used.Id, Ct))!.Popularity);
    }

    [Fact]
    public void ListedQuery_SortsByPopularity_WithTheUnknownExternalOnesLast()
    {
        using var db = new CatalogDbContextDesignTimeFactory().CreateDbContext([]);

        var sql = new PostgresDrinkRepository(db).ListedQuery(null).ToQueryString();

        Assert.Contains("ORDER BY d.\"Popularity\" DESC, d.\"ExternalPopularity\" IS NULL, d.\"ExternalPopularity\" DESC, d.\"Name\"", sql, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddImported_AgainRefreshesTheExternalPopularity()
    {
        RequireDocker();
        var externalId = "off:p" + Guid.NewGuid().ToString("N")[..12];
        var first = Imported(externalId, "Pop " + externalId, "Birrificio") with { ExternalPopularity = 4 };
        await new PostgresDrinkRepository(NewContext()).AddImportedAsync([first], Ct);

        await new PostgresDrinkRepository(NewContext()).AddImportedAsync([Imported(externalId, "Pop " + externalId, "Birrificio") with { ExternalPopularity = 40 }], Ct);

        Assert.Equal(40, (await new PostgresDrinkRepository(NewContext()).GetAsync(first.Id, Ct))!.ExternalPopularity);
    }

    private static Drink Approved(string externalId, string name, int? externalPopularity)
    {
        return Imported(externalId, name, "Cantina") with { Status = DrinkStatus.Approved, ExternalPopularity = externalPopularity };
    }

    private static Guid IdOf(DrinkView drink)
    {
        return drink.Id;
    }

    private static Drink Imported(string externalId, string name, string? producer)
    {
        var candidate = new ImportCandidate(DrinkSource.OpenFoodFacts, externalId, DrinkCategory.Beer, name, producer, null, "https://images.openfoodfacts.org/x.jpg", "Open Food Facts", "CC BY-SA 3.0", null, null);
        return Drink.Imported(Guid.NewGuid(), candidate, Now);
    }

    [Fact]
    public async Task Export_HasOnlyTheDrinksTheUserProposed()
    {
        RequireDocker();
        await using var db = NewContext();
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var draft = new DrinkDraft(DrinkCategory.Beer, "Birra proposta", null, "IPA", "IT", null, 6m);
        var mine = Drink.Proposed(Guid.NewGuid(), draft, "me", now);
        db.Drinks.AddRange(mine, Drink.Proposed(Guid.NewGuid(), draft with { Name = "Altra" }, "other", now));
        await db.SaveChangesAsync(Ct);

        var export = await new PostgresUserDataExportRepository(NewContext()).ExportAsync("me", Ct);

        Assert.Equal(mine.Id, Assert.Single(export.Proposals).Id);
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
