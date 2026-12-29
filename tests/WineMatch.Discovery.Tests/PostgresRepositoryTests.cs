using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories;
using WineMatch.Discovery.Repositories.IMPL;

namespace WineMatch.Discovery.Tests;

/// <summary>Real PostgreSQL with the real migrations. Skipped when Docker is not available.</summary>
public sealed class PostgresRepositoryTests : IAsyncLifetime
{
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
    public async Task Migrations_MatchTheModel()
    {
        RequireDocker();
        await using var db = NewContext();

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Find_AppliesFiltersAndSeen_OnTheRealDatabase()
    {
        RequireDocker();
        await using var db = NewContext();
        var candidates = new PostgresCandidateRepository(db);
        var state = new PostgresPoolStateRepository(db);
        var today = new DateOnly(2026, 12, 28);
        await candidates.SaveAsync(Candidate("viewer", "IT", "Woman", today.AddYears(-30), 3), Ct);
        await candidates.SaveAsync(Candidate("shown", "IT", "Man", today.AddYears(-35), 3), Ct);
        await candidates.SaveAsync(Candidate("seen", "IT", "Man", today.AddYears(-35), 3), Ct);
        await candidates.SaveAsync(Candidate("few", "IT", "Man", today.AddYears(-35), 2), Ct);
        await candidates.SaveAsync(Candidate("old", "IT", "Man", today.AddYears(-41), 3), Ct);
        await candidates.SaveAsync(Candidate("woman", "IT", "Woman", today.AddYears(-35), 3), Ct);
        await candidates.SaveAsync(Candidate("unsaid", "IT", null, today.AddYears(-35), 3), Ct);
        await candidates.SaveAsync(Candidate("french", "FR", "Man", today.AddYears(-35), 3), Ct);
        await state.MarkSeenAsync("viewer", ["seen", "seen"], DateTimeOffset.UtcNow, Ct);
        var settings = new PoolSettings { UserId = "viewer", CountryCode = "IT", MinAgeFilter = 20, MaxAgeFilter = 40, Genders = ["Man"], SimilarPercent = 70 };

        var found = await candidates.FindAsync(CandidateFilter.From(settings, today, 100), Ct);

        Assert.Equal(["shown"], found.Select(c => c.UserId));
        Assert.Equal(["k:Wine"], found[0].FeatureKeys);
        Assert.Equal([0.5], found[0].FeatureWeights);
    }

    [Fact]
    public async Task Save_AnOlderSnapshot_DoesNotOverwriteANewerOne()
    {
        RequireDocker();
        await using var db = NewContext();
        var candidates = new PostgresCandidateRepository(db);
        var newer = Candidate("u", "IT", "Man", new DateOnly(1990, 1, 1), 5) with { ChangedAt = DateTimeOffset.UtcNow };

        await candidates.SaveAsync(newer, Ct);
        await candidates.SaveAsync(newer with { DrinkCount = 1, ChangedAt = newer.ChangedAt.AddMinutes(-1) }, Ct);

        Assert.Equal(5, (await candidates.GetAsync("u", Ct))!.DrinkCount);
    }

    [Fact]
    public async Task Settings_Likes_Cursor_RoundTrip()
    {
        RequireDocker();
        await using var db = NewContext();
        var state = new PostgresPoolStateRepository(db);
        var likes = new PostgresLikeRepository(db);
        var settings = new PoolSettings { UserId = "a", CountryCode = null, MinAgeFilter = 18, MaxAgeFilter = 99, Genders = ["NonBinary"], SimilarPercent = 30, UpdatedAt = DateTimeOffset.UtcNow };

        await state.SaveSettingsAsync(settings, Ct);
        await state.SaveSettingsAsync(settings with { SimilarPercent = 40 }, Ct);
        await likes.AddAsync(TasteLike.Create("b", "a", DateTimeOffset.UtcNow), Ct);
        await likes.AddAsync(TasteLike.Create("b", "a", DateTimeOffset.UtcNow), Ct);
        var cursor = SyncCursor.Start(SyncCursor.ProfilesName) with { ChangedAt = DateTimeOffset.UtcNow, UserId = "z" };
        await state.SaveCursorAsync(cursor, Ct);
        await state.SaveCursorAsync(cursor with { UserId = "zz" }, Ct);

        Assert.Equal(40, (await state.GetSettingsAsync("a", Ct))!.SimilarPercent);
        Assert.Equal(["NonBinary"], (await state.GetSettingsAsync("a", Ct))!.Genders);
        Assert.Equal(1, (await likes.ListReceivedAsync("a", PageRequest.Create(1, 10), Ct)).Total);
        Assert.Equal("zz", (await state.GetCursorAsync(SyncCursor.ProfilesName, Ct)).UserId);
        Assert.Equal(1, await likes.DeleteUserDataAsync("a", Ct));
    }

    [Fact]
    public void PoolQuery_ExcludesSeenWithASubquery_AndOrdersByChange()
    {
        using var db = new DiscoveryDbContextDesignTimeFactory().CreateDbContext([]);
        var filter = new CandidateFilter("v", "IT", null, new DateOnly(1980, 1, 1), new DateOnly(2000, 1, 1), ["Man"], 50);

        var sql = new PostgresCandidateRepository(db).Find(filter).ToQueryString();

        Assert.Contains("NOT EXISTS", sql, StringComparison.Ordinal);
        Assert.Contains("ORDER BY c.\"ChangedAt\" DESC", sql, StringComparison.Ordinal);
        Assert.Contains("LIMIT", sql, StringComparison.Ordinal);
    }

    private static Candidate Candidate(string userId, string country, string? gender, DateOnly birthDate, int drinks)
    {
        return new Candidate
        {
            UserId = userId,
            CountryCode = country,
            CityOsmId = "R1",
            BirthDate = birthDate.AddDays(-1),
            Gender = gender,
            DrinkCount = drinks,
            FeatureKeys = ["k:Wine"],
            FeatureWeights = [0.5],
            ChangedAt = DateTimeOffset.UtcNow,
        };
    }

    [Fact]
    public async Task Export_HasTheLikesGivenAndReceived_AndTheProfilesSeen()
    {
        RequireDocker();
        await using var db = NewContext();
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        db.Likes.AddRange(TasteLike.Create("me", "a", now), TasteLike.Create("b", "me", now), TasteLike.Create("x", "y", now));
        db.Seen.AddRange(SeenProfile.Create("me", "a", now), SeenProfile.Create("a", "me", now));
        await db.SaveChangesAsync(Ct);

        var export = await new PostgresUserDataExportRepository(NewContext()).ExportAsync("me", Ct);

        Assert.Equal("a", Assert.Single(export.LikesGiven).ToUserId);
        Assert.Equal("b", Assert.Single(export.LikesReceived).FromUserId);
        Assert.Equal("a", Assert.Single(export.Seen).SeenUserId);
        Assert.Null(export.Settings);
        Assert.Null(export.TasteVector);
    }

    private void RequireDocker()
    {
        Assert.SkipWhen(_postgres is null, "Docker is not available.");
    }

    private DiscoveryDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<DiscoveryDbContext>()
            .UseNpgsql(_postgres!.GetConnectionString(), DiscoveryDbContext.ConfigureNpgsql)
            .Options;
        return new DiscoveryDbContext(options);
    }
}
