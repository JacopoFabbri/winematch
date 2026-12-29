using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WineMatch.ServiceDefaults.Models;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories;
using WineMatch.Social.Repositories.IMPL;

namespace WineMatch.Social.Tests;

/// <summary>Real PostgreSQL with the real migrations and the retry strategy of Aspire. Skipped without Docker.</summary>
public sealed class PostgresRepositoryTests : IAsyncLifetime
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
        using var db = new SocialDbContextDesignTimeFactory().CreateDbContext([]);

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Feed_PagesByTimeAndId_AndIncludesTaggedPosts()
    {
        RequireDocker();
        await using var db = NewContext();
        var posts = new PostgresPostRepository(db);
        var a1 = NewPost("a", Now);
        var a2 = NewPost("a", Now.AddMinutes(1));
        var a3 = NewPost("a", Now.AddMinutes(1));
        var tagging = NewPost("c", Now.AddMinutes(2));
        var other = NewPost("d", Now.AddMinutes(3));
        Assert.True(await posts.TryAddAsync(a1, [], Ct));
        Assert.False(await posts.TryAddAsync(a1, [], Ct));
        await posts.TryAddAsync(a2, [], Ct);
        await posts.TryAddAsync(a3, [], Ct);
        await posts.TryAddAsync(tagging, ["v"], Ct);
        await posts.TryAddAsync(other, [], Ct);

        var first = await posts.ListFeedAsync(["a"], "v", [], null, 2, Ct);
        var rest = await posts.ListFeedAsync(["a"], "v", [], PostCursor.From(first[^1]), 10, Ct);

        var all = first.Concat(rest).Select(p => p.Id).ToList();
        Assert.Equal(4, all.Count);
        Assert.Equal(tagging.Id, all[0]);
        Assert.Equal(a1.Id, all[^1]);
        Assert.Equal(new[] { a2.Id, a3.Id }.Order(), all.Skip(1).Take(2).Order());
        Assert.DoesNotContain(other.Id, all);
    }

    [Fact]
    public async Task DeletingAPost_TakesItsTagsLikesAndComments_AndStatsCountThem()
    {
        RequireDocker();
        await using var db = NewContext();
        var posts = new PostgresPostRepository(db);
        var likes = new PostgresPostLikeRepository(db);
        var comments = new PostgresPostCommentRepository(db);
        var post = NewPost("a", Now);
        await posts.TryAddAsync(post, ["b"], Ct);
        Assert.True(await likes.TryAddAsync(PostLike.Create(post.Id, "b", Now), Ct));
        Assert.False(await likes.TryAddAsync(PostLike.Create(post.Id, "b", Now), Ct));
        await comments.TryAddAsync(PostComment.Create(Guid.NewGuid(), post.Id, "b", "Ciao", Now), Ct);

        var stats = Assert.Single(await posts.ListStatsAsync([post.Id], "b", [], Ct));
        Assert.Equal(new PostStats(post.Id, 1, 1, true), stats);
        // A blocked user: neither their comments nor their tags.
        Assert.Equal(0, Assert.Single(await posts.ListStatsAsync([post.Id], "a", ["b"], Ct)).Comments);
        Assert.Empty(await posts.ListTagsAsync([post.Id], ["b"], Ct));
        Assert.Equal(0, (await comments.ListAsync(post.Id, ["b"], PageRequest.Create(1, 10), Ct)).Total);
        Assert.Empty(await posts.ListFeedAsync(["a"], "b", ["a"], null, 10, Ct));
        Assert.False(await posts.DeleteAsync(post.Id, "b", Ct));
        Assert.True(await posts.DeleteAsync(post.Id, "a", Ct));
        Assert.Equal(0, await db.Tags.CountAsync(Ct));
        Assert.Equal(0, await db.Likes.CountAsync(Ct));
        Assert.Equal(0, await db.Comments.CountAsync(Ct));
    }

    private static Post NewPost(string authorId, DateTimeOffset at)
    {
        var draft = new PostDraft(Guid.NewGuid(), Guid.NewGuid(), 2019, 90, "Testo", new PostPlace("N1", "Bar", null, "IT", 45, 9), [], 100, 100);
        return Post.Create(authorId, draft, new DrinkRef(draft.DrinkId, DrinkCategory.Wine, "Barolo", null, "Approved", true), at);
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

    private SocialDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<SocialDbContext>()
            .UseNpgsql(_postgres!.GetConnectionString(), ConfigureNpgsql)
            .Options;
        return new SocialDbContext(options);
    }

    private static void ConfigureNpgsql(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder npgsql)
    {
        SocialDbContext.ConfigureNpgsql(npgsql);
        npgsql.EnableRetryOnFailure(RetryCount);
    }
}
