using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories;
using WineMatch.Profiles.Repositories.IMPL;

namespace WineMatch.Profiles.Tests;

/// <summary>Follows and photos on a real PostgreSQL with the real migrations. Skipped when Docker is not available.</summary>
public sealed class PostgresFollowRepositoryTests : IAsyncLifetime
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
    public async Task Lists_JoinTheNames_AndMutualsNeedBothDirections()
    {
        RequireDocker();
        await using var db = NewContext();
        foreach (var (id, name) in new[] { ("a", "Anna"), ("b", "Bruno"), ("c", "Carla") })
        {
            db.Profiles.Add(Profile.Create(id, new ProfileDraft(name, new DateOnly(1990, 1, 1), null, new City("R1", "Milano", null, "IT", 45, 9), null), Now));
        }

        await db.SaveChangesAsync(Ct);
        var follows = new PostgresFollowRepository(db);
        Assert.True(await follows.TryAddAsync(Follow.Request("a", "b", Now), Ct));
        Assert.False(await follows.TryAddAsync(Follow.Request("a", "b", Now), Ct));
        Assert.True(await follows.AcceptAsync("a", "b", Now, Ct));
        Assert.False(await follows.AcceptAsync("a", "b", Now, Ct));
        await follows.TryAddAsync(Follow.AcceptedNow("b", "a", Now), Ct);
        await follows.TryAddAsync(Follow.Request("c", "a", Now), Ct);

        var mutuals = await follows.ListMutualsAsync("a", 10, Ct);
        var (requests, total) = await follows.ListFollowersAsync("a", FollowStatus.Pending, PageRequest.Create(1, 10), Ct);
        var counts = await follows.CountAsync("a", Ct);

        Assert.Equal("Bruno", Assert.Single(mutuals).DisplayName);
        Assert.Equal(1, total);
        Assert.Equal("Carla", requests[0].DisplayName);
        Assert.Equal(new FollowCounts(1, 1, 1), counts);
        Assert.Equal(3, await follows.DeleteUserAsync("a", Ct));
    }

    [Fact]
    public async Task ConcurrentPhotoUploads_NeverPassTheLimit_AndKeepPositionsDense()
    {
        RequireDocker();
        const string userId = "photos-user";

        var added = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => AddPhotoAsync(userId)));

        await using var db = NewContext();
        var photos = await new PostgresProfilePhotoRepository(db).ListAsync(userId, Ct);
        Assert.Equal(ProfilePhoto.MaxPerUser, added.Count(a => a));
        Assert.Equal(Enumerable.Range(0, ProfilePhoto.MaxPerUser), photos.Select(p => p.Position));
        Assert.True(await new PostgresProfilePhotoRepository(db).MakePrimaryAsync(userId, photos[4].Id, Ct));
        Assert.NotNull(await new PostgresProfilePhotoRepository(db).DeleteAsync(userId, photos[0].Id, Ct));
        var after = await new PostgresProfilePhotoRepository(db).ListAsync(userId, Ct);
        Assert.Equal(photos[4].Id, after[0].Id);
        Assert.Equal(Enumerable.Range(0, ProfilePhoto.MaxPerUser - 1), after.Select(p => p.Position));
    }

    [Fact]
    public async Task SearchByName_TakesTheTextLiterally_AndSkipsSuspendedAccounts()
    {
        RequireDocker();
        await using var db = NewContext();
        foreach (var (id, name) in new[] { ("s1", "Zoe"), ("s2", "Anna Zoe"), ("s3", "Zoe Sospesa"), ("s4", "100% Zoe"), ("s5", "Zoe Esclusa") })
        {
            db.Profiles.Add(Profile.Create(id, new ProfileDraft(name, new DateOnly(1990, 1, 1), null, new City("R1", "Milano", null, "IT", 45, 9), null), Now));
        }

        db.Suspensions.Add(Suspension.Create("s3", "admin", Now));
        await db.SaveChangesAsync(Ct);
        var profiles = new PostgresProfileRepository(db);

        var byName = await profiles.SearchByNameAsync("zoe", ["s5"], 10, Ct);
        var percent = await profiles.SearchByNameAsync("0%", [], 10, Ct);
        var wildcard = await profiles.SearchByNameAsync("Z_e", [], 10, Ct);

        Assert.Equal("s1", byName[0].UserId);
        Assert.Equal(["s1", "s2", "s4"], byName.Select(p => p.UserId).Order());
        Assert.Equal("s4", Assert.Single(percent).UserId);
        Assert.Empty(wildcard);
    }

    private async Task<bool> AddPhotoAsync(string userId)
    {
        await using var db = NewContext();
        var photo = await new PostgresProfilePhotoRepository(db).AddAsync(userId, new AddProfilePhotoRequest(Guid.NewGuid(), 10, 10), ProfilePhoto.MaxPerUser, Now, Ct);
        return photo is not null;
    }

    [Fact]
    public async Task Export_HasTheUsersFollowsBothWays_ButOnlyTheBlocksTheUserMade()
    {
        RequireDocker();
        await using var db = NewContext();
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        db.Follows.AddRange(Follow.Request("me", "a", now), Follow.AcceptedNow("b", "me", now), Follow.Request("x", "y", now));
        db.Blocks.AddRange(Block.Create("me", "c", now), Block.Create("d", "me", now));
        await db.SaveChangesAsync(Ct);

        var export = await new PostgresUserDataExportRepository(NewContext()).ExportAsync("me", Ct);

        Assert.Null(export.Profile);
        Assert.Equal(["a", "me"], export.Follows.Select(FolloweeOf).Order());
        // Who blocked the user is someone else's data.
        Assert.Equal("c", Assert.Single(export.Blocks).BlockedId);
        Assert.Empty(export.Reports);
    }

    [Fact]
    public async Task AgeDeclaration_IsReplaced_Exported_AndDeleted()
    {
        RequireDocker();
        var first = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        await new PostgresAgeDeclarationRepository(NewContext()).SaveAsync(AgeDeclaration.Create("adult", new DateOnly(1980, 1, 2), first), Ct);
        await new PostgresAgeDeclarationRepository(NewContext()).SaveAsync(AgeDeclaration.Create("adult", new DateOnly(1990, 3, 4), first.AddDays(1)), Ct);

        var export = await new PostgresUserDataExportRepository(NewContext()).ExportAsync("adult", Ct);
        var deleted = await new PostgresAgeDeclarationRepository(NewContext()).DeleteUserAsync("adult", Ct);

        Assert.Equal(AgeDeclaration.Create("adult", new DateOnly(1990, 3, 4), first.AddDays(1)), export.AgeDeclaration);
        Assert.Equal(1, deleted);
        Assert.Null(await new PostgresAgeDeclarationRepository(NewContext()).GetAsync("adult", Ct));
    }

    private static string FolloweeOf(Follow follow)
    {
        return follow.FolloweeId;
    }

    private void RequireDocker()
    {
        Assert.SkipWhen(_postgres is null, "Docker is not available.");
    }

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
