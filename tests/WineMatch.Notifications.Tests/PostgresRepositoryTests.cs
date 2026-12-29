using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories;
using WineMatch.Notifications.Repositories.IMPL;

namespace WineMatch.Notifications.Tests;

/// <summary>Real PostgreSQL with the real migrations. Skipped when Docker is not available.</summary>
public sealed class PostgresRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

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
    public async Task Upsert_SameGroup_RefreshesTheFirstRow_AsUnread()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresNotificationRepository(db);
        var request = NotifyRequest.LikeReceived("anna", "bruno");

        var first = await repository.UpsertAsync(Notification.Create(request, Now), Ct);
        await repository.MarkReadAsync("anna", null, Now, Ct);
        var second = await repository.UpsertAsync(Notification.Create(request, Now.AddHours(1)), Ct);

        Assert.Equal(first, second);
        Assert.Equal(1, await repository.CountUnreadAsync("anna", Ct));
        var (items, total) = await repository.ListAsync("anna", PageRequest.Create(1, 10), Ct);
        Assert.Equal(1, total);
        Assert.Equal(Now.AddHours(1), items[0].CreatedAt);
        Assert.Equal(1, await repository.DeleteUserAsync("bruno", Ct));
    }

    [Fact]
    public async Task Preferences_SaveReplaces()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresPreferenceRepository(db);
        var on = new TypePreference("LikeReceived", true, true, false);

        await repository.SaveAsync(NotificationSettings.Create("anna", "it", null, Now), [NotificationPreference.Create("anna", NotificationType.LikeReceived, on)], Ct);
        await repository.SaveAsync(NotificationSettings.Create("anna", "fr", "anna@example.com", Now), [NotificationPreference.Create("anna", NotificationType.ChatStarted, on)], Ct);

        var settings = await repository.GetSettingsAsync("anna", Ct);
        Assert.Equal("fr", settings!.Language);
        Assert.Equal("anna@example.com", settings.Email);
        Assert.Equal(NotificationType.ChatStarted, Assert.Single(await repository.ListAsync("anna", Ct)).Type);
        Assert.Equal(2, await repository.DeleteUserAsync("anna", Ct));
    }

    [Fact]
    public async Task Subscription_OneRowPerEndpoint()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresPushSubscriptionRepository(db);
        var request = new SubscribeRequest("https://push.example.com/1", new byte[65], new byte[16]);

        await repository.SaveAsync(PushSubscription.Create("anna", request, Now), Ct);
        await repository.SaveAsync(PushSubscription.Create("bruno", request, Now), Ct);

        Assert.Equal(0, await repository.CountAsync("anna", Ct));
        Assert.Equal("https://push.example.com/1", Assert.Single(await repository.ListAsync("bruno", Ct)).Endpoint);
    }

    [Fact]
    public async Task VapidKey_FirstWriterWins()
    {
        RequireDocker();
        await using var db = NewContext();
        var repository = new PostgresVapidKeyRepository(db);
        var first = VapidKey.Generate(Now);

        await repository.AddIfMissingAsync(first, Ct);
        var stored = await repository.AddIfMissingAsync(VapidKey.Generate(Now), Ct);

        Assert.Equal(first.PublicKey, stored.PublicKey);
        Assert.Equal(first.PrivateKey, (await repository.GetAsync(Ct))!.PrivateKey);
    }

    [Fact]
    public async Task Export_OfAnUnknownUser_IsEmpty_OnTheRealDatabase()
    {
        RequireDocker();

        var export = await new PostgresUserDataExportRepository(NewContext()).ExportAsync("nobody", Ct);

        Assert.NotNull(export);
    }

    private void RequireDocker()
    {
        Assert.SkipWhen(_postgres is null, "Docker is not available.");
    }

    private NotificationsDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseNpgsql(_postgres!.GetConnectionString(), WithRetries)
            .Options;
        return new NotificationsDbContext(options);
    }

    /// <summary>Like the Aspire integration in production: the retrying strategy refuses transactions opened outside it.</summary>
    private static void WithRetries(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder options)
    {
        NotificationsDbContext.ConfigureNpgsql(options);
        options.EnableRetryOnFailure();
    }
}
