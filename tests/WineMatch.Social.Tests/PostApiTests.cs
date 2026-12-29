using System.Net;
using System.Net.Http.Json;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.Social.Models;

namespace WineMatch.Social.Tests;

public sealed class PostApiTests : IClassFixture<SocialFactory>
{
    private static readonly string[] ExpectedProblems =
        ["vintage:OUT_OF_RANGE", "score:OUT_OF_RANGE", "text:TOO_LONG", "place:INVALID_FORMAT", "photo:OUT_OF_RANGE", "taggedUserIds:NOT_MUTUAL"];

    private readonly SocialFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public PostApiTests(SocialFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Post_IsSeenByAuthorFollowersAndTagged_NotByOthers()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, carla, dario) = (NewUser(), NewUser(), NewUser(), NewUser());
        _factory.Profiles.Mutual(anna, carla);
        _factory.Profiles.Follow(bruno, anna);
        var request = NewRequest(tags: [carla]) with { Score = 92, Vintage = 2019, Text = "  Grande.  ", Place = new PostPlace("N1", "Enoteca", "Milano", "it", 45.4, 9.1) };

        var created = await CreateAsync(client, anna, request);
        var again = await CreateAsync(client, anna, request);
        var byFollower = await client.GetAsync($"internal/social/posts/{created.Id}?viewerId={bruno}", Ct);
        var byTagged = await client.GetAsync($"internal/social/posts/{created.Id}?viewerId={carla}", Ct);
        var byStranger = await client.GetAsync($"internal/social/posts/{created.Id}?viewerId={dario}", Ct);

        Assert.Equal("Grande.", created.Text);
        Assert.Equal("IT", created.Place!.CountryCode);
        Assert.Equal("Barolo", created.DrinkName);
        Assert.Equal([carla], created.TaggedUserIds);
        Assert.Equal(created.Id, again.Id);
        Assert.Equal(HttpStatusCode.OK, byFollower.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byTagged.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, byStranger.StatusCode);
        Assert.Equal(ErrorCodes.PostNotFound, await ProblemReader.CodeAsync(byStranger));
        // One notification for the tag, not for the repeated call.
        Assert.Single(_factory.Publisher.OfType<PostTagged>(), m => m.PostId == created.Id && m.TaggedUserId == carla);
    }

    [Fact]
    public async Task InvalidPost_ListsEveryProblem_AndAnUnapprovedDrinkIsRejected()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        _factory.Profiles.Follow(anna, bruno);
        var bad = NewRequest(tags: [bruno]) with { Score = 0, Vintage = 1700, Text = new string('x', Post.TextMaxLength + 1), Place = new PostPlace("", "x", null, "ITA", 0, 0), PhotoWidth = 0 };
        var pending = NewRequest() with { DrinkId = _factory.Catalog.Add("Proposto", "Pending") };

        var invalid = await client.PostAsJsonAsync($"internal/social/users/{anna}/posts", bad, Json.Options, Ct);
        var unapproved = await client.PostAsJsonAsync($"internal/social/users/{anna}/posts", pending, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(ExpectedProblems, await ProblemReader.ProblemsAsync(invalid));
        Assert.Equal(HttpStatusCode.Conflict, unapproved.StatusCode);
        Assert.Equal(ErrorCodes.DrinkNotApproved, await ProblemReader.CodeAsync(unapproved));
    }

    [Fact]
    public async Task LikesAndComments_NotifyTheAuthor_AndOnlyAuthorsMayDeleteComments()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, carla, dario) = (NewUser(), NewUser(), NewUser(), NewUser());
        _factory.Profiles.Follow(bruno, anna);
        _factory.Profiles.Follow(carla, anna);
        var post = await CreateAsync(client, anna, NewRequest());

        var liked = await (await client.PutAsync($"internal/social/posts/{post.Id}/likes/{bruno}", null, Ct)).Content.ReadFromJsonAsync<LikeState>(Json.Options, Ct);
        await client.PutAsync($"internal/social/posts/{post.Id}/likes/{bruno}", null, Ct);
        await client.PutAsync($"internal/social/posts/{post.Id}/likes/{anna}", null, Ct);
        var unliked = await (await client.DeleteAsync($"internal/social/posts/{post.Id}/likes/{bruno}", Ct)).Content.ReadFromJsonAsync<LikeState>(Json.Options, Ct);
        var strangerLike = await client.PutAsync($"internal/social/posts/{post.Id}/likes/{dario}", null, Ct);
        var comment = await AddCommentAsync(client, post.Id, bruno, " Buono! ");
        var ownComment = await AddCommentAsync(client, post.Id, anna, "Grazie");
        var emptyComment = await client.PostAsJsonAsync($"internal/social/posts/{post.Id}/comments?userId={bruno}", new AddCommentRequest(Guid.NewGuid(), "  "), Json.Options, Ct);
        var byOtherFollower = await client.DeleteAsync($"internal/social/posts/{post.Id}/comments/{comment.Id}?userId={carla}", Ct);
        var byPostOwner = await client.DeleteAsync($"internal/social/posts/{post.Id}/comments/{comment.Id}?userId={anna}", Ct);
        var comments = await client.GetFromJsonAsync<CommentPage>($"internal/social/posts/{post.Id}/comments?viewerId={carla}", Json.Options, Ct);
        var view = await client.GetFromJsonAsync<PostView>($"internal/social/posts/{post.Id}?viewerId={anna}", Json.Options, Ct);

        Assert.Equal(new LikeState(true, 1), liked);
        Assert.Equal(new LikeState(false, 1), unliked);
        Assert.Equal(HttpStatusCode.NotFound, strangerLike.StatusCode);
        Assert.Equal("Buono!", comment.Text);
        Assert.Equal(ErrorCodes.ValidationFailed, await ProblemReader.CodeAsync(emptyComment));
        Assert.Equal(ErrorCodes.CommentNotFound, await ProblemReader.CodeAsync(byOtherFollower));
        Assert.Equal(HttpStatusCode.NoContent, byPostOwner.StatusCode);
        Assert.Equal(ownComment.Id, Assert.Single(comments!.Items).Id);
        Assert.True(view!.LikedByViewer);
        Assert.Equal(1, view.CommentCount);
        // Only the likes and comments of others reach the author.
        Assert.Equal([bruno], _factory.Publisher.OfType<PostLiked>().Where(m => m.PostId == post.Id).Select(m => m.LikerId));
        Assert.Equal([bruno], _factory.Publisher.OfType<PostUnliked>().Where(m => m.PostId == post.Id).Select(m => m.LikerId));
        Assert.Equal([bruno], _factory.Publisher.OfType<PostCommented>().Where(m => m.PostId == post.Id).Select(m => m.CommenterId));
    }

    [Fact]
    public async Task Block_HidesCommentsCountsAndTags_InBothDirections_AndOnlyForThoseTwo()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, carla) = (NewUser(), NewUser(), NewUser());
        _factory.Profiles.Mutual(anna, bruno);
        _factory.Profiles.Mutual(anna, carla);
        var post = await CreateAsync(client, anna, NewRequest(tags: [bruno, carla]));
        var byBruno = await AddCommentAsync(client, post.Id, bruno, "Da Bruno");
        var byCarla = await AddCommentAsync(client, post.Id, carla, "Da Carla");

        _factory.Profiles.Block(carla, bruno);

        var seenByCarla = await client.GetFromJsonAsync<PostView>($"internal/social/posts/{post.Id}?viewerId={carla}", Json.Options, Ct);
        var commentsForCarla = await client.GetFromJsonAsync<CommentPage>($"internal/social/posts/{post.Id}/comments?viewerId={carla}", Json.Options, Ct);
        var seenByBruno = await client.GetFromJsonAsync<PostView>($"internal/social/posts/{post.Id}?viewerId={bruno}", Json.Options, Ct);
        var commentsForBruno = await client.GetFromJsonAsync<CommentPage>($"internal/social/posts/{post.Id}/comments?viewerId={bruno}", Json.Options, Ct);
        var seenByAnna = await client.GetFromJsonAsync<PostView>($"internal/social/posts/{post.Id}?viewerId={anna}", Json.Options, Ct);

        Assert.Equal([carla], seenByCarla!.TaggedUserIds);
        Assert.Equal(1, seenByCarla.CommentCount);
        Assert.Equal((byCarla.Id, 1), (Assert.Single(commentsForCarla!.Items).Id, commentsForCarla.Total));
        Assert.Equal([bruno], seenByBruno!.TaggedUserIds);
        Assert.Equal(byBruno.Id, Assert.Single(commentsForBruno!.Items).Id);
        Assert.Equal((2, 2), (seenByAnna!.TaggedUserIds.Count, seenByAnna.CommentCount));
    }

    [Fact]
    public async Task Tag_NoLongerOpensThePost_WhenAuthorAndTaggedBlockedEachOther()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        _factory.Profiles.Mutual(anna, bruno);
        var post = await CreateAsync(client, anna, NewRequest(tags: [bruno]));
        var before = await client.GetAsync($"internal/social/posts/{post.Id}?viewerId={bruno}", Ct);

        _factory.Profiles.Block(bruno, anna);

        var after = await client.GetAsync($"internal/social/posts/{post.Id}?viewerId={bruno}", Ct);
        var feed = await client.GetFromJsonAsync<PostPage>($"internal/social/users/{bruno}/feed", Json.Options, Ct);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal(ErrorCodes.PostNotFound, await ProblemReader.CodeAsync(after));
        Assert.Empty(feed!.Items);
    }

    [Fact]
    public async Task Tag_OutlivesTheFollow_AndOnlyTheTaggedUserLeavesThePost()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, carla) = (NewUser(), NewUser(), NewUser());
        _factory.Profiles.Mutual(anna, bruno);
        _factory.Profiles.Mutual(anna, carla);
        var post = await CreateAsync(client, anna, NewRequest(tags: [bruno, carla]));
        _factory.Profiles.Unfollow(bruno, anna);
        var tagged = await client.GetAsync($"internal/social/posts/{post.Id}?viewerId={bruno}", Ct);

        var removed = await client.DeleteAsync($"internal/social/posts/{post.Id}/tags/{bruno}", Ct);
        var again = await client.DeleteAsync($"internal/social/posts/{post.Id}/tags/{bruno}", Ct);
        var after = await client.GetAsync($"internal/social/posts/{post.Id}?viewerId={bruno}", Ct);
        var byAnna = await client.GetFromJsonAsync<PostView>($"internal/social/posts/{post.Id}?viewerId={anna}", Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, tagged.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
        Assert.Equal([carla], byAnna!.TaggedUserIds);
        Assert.Single(_factory.Publisher.OfType<PostUntagged>(), m => m.PostId == post.Id && m.TaggedUserId == bruno);
    }

    [Fact]
    public async Task OneComment_IsReadOnlyWithItsVisiblePost()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, dario) = (NewUser(), NewUser(), NewUser());
        _factory.Profiles.Mutual(anna, bruno);
        var post = await CreateAsync(client, anna, NewRequest());
        var other = await CreateAsync(client, anna, NewRequest());
        var comment = await AddCommentAsync(client, post.Id, bruno, "Ciao");

        var found = await client.GetFromJsonAsync<CommentView>($"internal/social/posts/{post.Id}/comments/{comment.Id}?viewerId={anna}", Json.Options, Ct);
        var wrongPost = await client.GetAsync($"internal/social/posts/{other.Id}/comments/{comment.Id}?viewerId={anna}", Ct);
        var stranger = await client.GetAsync($"internal/social/posts/{post.Id}/comments/{comment.Id}?viewerId={dario}", Ct);

        Assert.Equal((bruno, "Ciao"), (found!.AuthorId, found.Text));
        Assert.Equal(ErrorCodes.CommentNotFound, await ProblemReader.CodeAsync(wrongPost));
        Assert.Equal(ErrorCodes.PostNotFound, await ProblemReader.CodeAsync(stranger));
    }

    [Fact]
    public async Task OwnComment_CanBeDeleted_AlsoWhenThePostIsNoLongerVisible()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        _factory.Profiles.Mutual(anna, bruno);
        var post = await CreateAsync(client, anna, NewRequest());
        var comment = await AddCommentAsync(client, post.Id, bruno, "Ciao");
        _factory.Profiles.Block(anna, bruno);

        var deleted = await client.DeleteAsync($"internal/social/posts/{post.Id}/comments/{comment.Id}?userId={bruno}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task ProfileAndFeed_ArePagedNewestFirst_AndPrivateToStrangers()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, carla, dario) = (NewUser(), NewUser(), NewUser(), NewUser());
        _factory.Profiles.Follow(bruno, anna);
        _factory.Profiles.Mutual(carla, dario);
        var annaPosts = new List<PostView>();
        for (var i = 0; i < 3; i++)
        {
            annaPosts.Add(await CreateAsync(client, anna, NewRequest()));
        }

        var tagging = await CreateAsync(client, carla, NewRequest(tags: [dario]));
        var own = await CreateAsync(client, bruno, NewRequest());

        var first = await client.GetFromJsonAsync<PostPage>($"internal/social/users/{anna}/posts?viewerId={bruno}&limit=2", Json.Options, Ct);
        var next = first!.Next!;
        var second = await client.GetFromJsonAsync<PostPage>(
            $"internal/social/users/{anna}/posts?viewerId={bruno}&limit=2&beforeAt={Uri.EscapeDataString(next.At.ToString("O"))}&beforeId={next.Id}", Json.Options, Ct);
        var strangers = await client.GetAsync($"internal/social/users/{anna}/posts?viewerId={dario}", Ct);
        var brunoFeed = await client.GetFromJsonAsync<PostPage>($"internal/social/users/{bruno}/feed", Json.Options, Ct);
        var darioFeed = await client.GetFromJsonAsync<PostPage>($"internal/social/users/{dario}/feed", Json.Options, Ct);

        var expected = annaPosts.Select(p => p.Id).Reverse().ToList();
        Assert.Equal(expected, first.Items.Concat(second!.Items).Select(p => p.Id));
        Assert.Null(second.Next);
        Assert.Equal(HttpStatusCode.Forbidden, strangers.StatusCode);
        Assert.Equal(ErrorCodes.PostsPrivate, await ProblemReader.CodeAsync(strangers));
        Assert.Equal(new[] { own.Id }.Concat(expected), brunoFeed!.Items.Select(p => p.Id));
        Assert.Equal([tagging.Id], darioFeed!.Items.Select(p => p.Id));
    }

    [Fact]
    public async Task Delete_IsOnlyForTheAuthor_AndTellsNotifications()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        _factory.Profiles.Follow(bruno, anna);
        var post = await CreateAsync(client, anna, NewRequest());

        var byOther = await client.DeleteAsync($"internal/social/users/{bruno}/posts/{post.Id}", Ct);
        var byAuthor = await client.DeleteAsync($"internal/social/users/{anna}/posts/{post.Id}", Ct);
        var after = await client.GetAsync($"internal/social/posts/{post.Id}?viewerId={anna}", Ct);

        Assert.Equal(ErrorCodes.PostNotFound, await ProblemReader.CodeAsync(byOther));
        Assert.Equal(HttpStatusCode.NoContent, byAuthor.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
        Assert.Single(_factory.Publisher.OfType<PostDeleted>(), m => m.PostId == post.Id && m.AuthorId == anna);
    }

    [Fact]
    public async Task UserData_DeletesPostsLikesCommentsAndTags()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        _factory.Profiles.Mutual(anna, bruno);
        var annaPost = await CreateAsync(client, anna, NewRequest(tags: [bruno]));
        var brunoPost = await CreateAsync(client, bruno, NewRequest());
        await client.PutAsync($"internal/social/posts/{brunoPost.Id}/likes/{anna}", null, Ct);
        await AddCommentAsync(client, brunoPost.Id, anna, "Ciao");

        var deletion = await (await client.DeleteAsync($"internal/social/users/{anna}/data", Ct)).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);
        var again = await (await client.DeleteAsync($"internal/social/users/{anna}/data", Ct)).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);
        var view = await client.GetFromJsonAsync<PostView>($"internal/social/posts/{brunoPost.Id}?viewerId={bruno}", Json.Options, Ct);

        Assert.Equal((1, 0, 1, 1), (deletion!.Posts, deletion.Tags, deletion.Likes, deletion.Comments));
        Assert.Equal([annaPost.Id], deletion.PostIds);
        Assert.Equal((0, 0, 0, 0), (again!.Posts, again.Tags, again.Likes, again.Comments));
        Assert.Equal((0, 0), (view!.LikeCount, view.CommentCount));
    }

    [Fact]
    public async Task PostCountPerDrink_IsPublishedOnCreateDeleteAndUserDeletion()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        var first = NewRequest();
        var drink = first.DrinkId;

        var post = await CreateAsync(client, anna, first);
        await CreateAsync(client, bruno, NewRequest() with { DrinkId = drink });
        (await client.DeleteAsync($"internal/social/users/{anna}/posts/{post.Id}", Ct)).EnsureSuccessStatusCode();
        (await client.DeleteAsync($"internal/social/users/{bruno}/data", Ct)).EnsureSuccessStatusCode();

        Assert.Equal([1, 2, 1, 0], _factory.Publisher.OfType<DrinkPostCountChanged>().Where(m => m.DrinkId == drink).Select(m => m.Count));
    }

    private CreatePostRequest NewRequest(IReadOnlyList<string>? tags = null)
    {
        return new CreatePostRequest(Guid.NewGuid(), _factory.Catalog.Add("Barolo"), null, null, null, null, tags, 1200, 900);
    }

    private static async Task<PostView> CreateAsync(HttpClient client, string authorId, CreatePostRequest request)
    {
        var response = await client.PostAsJsonAsync($"internal/social/users/{authorId}/posts", request, Json.Options, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PostView>(Json.Options, Ct))!;
    }

    private static async Task<CommentView> AddCommentAsync(HttpClient client, Guid postId, string userId, string text)
    {
        var response = await client.PostAsJsonAsync($"internal/social/posts/{postId}/comments?userId={userId}", new AddCommentRequest(Guid.NewGuid(), text), Json.Options, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CommentView>(Json.Options, Ct))!;
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }
}
