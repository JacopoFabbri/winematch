using WineMatch.Social.Models;
using WineMatch.Social.Services.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.Services.IMPL;

public sealed class PostService : IPostService
{
    private readonly IPostDraftSubService _drafts;
    private readonly IPostStoreSubService _store;
    private readonly IPostAccessSubService _access;
    private readonly IPostFeedSubService _feed;
    private readonly IBlockedUsersSubService _blocked;
    private readonly ISocialEventsSubService _events;
    private readonly IDrinkCountSubService _drinkCounts;
    private readonly TimeProvider _time;

    public PostService(
        IPostDraftSubService drafts,
        IPostStoreSubService store,
        IPostAccessSubService access,
        IPostFeedSubService feed,
        IBlockedUsersSubService blocked,
        ISocialEventsSubService events,
        IDrinkCountSubService drinkCounts,
        TimeProvider time)
    {
        _drafts = drafts;
        _store = store;
        _access = access;
        _feed = feed;
        _blocked = blocked;
        _events = events;
        _drinkCounts = drinkCounts;
        _time = time;
    }

    public async Task<PostView> CreateAsync(string authorId, CreatePostRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var draft = await _drafts.ValidateAsync(authorId, request, now, ct);
        var drink = await _drafts.RequireListedDrinkAsync(draft.DrinkId, ct);
        var created = await _store.CreateAsync(authorId, draft, drink, now, ct);
        await _events.TaggedAsync(created, now, ct);
        await _drinkCounts.PublishAsync([created.Post.DrinkId], now, ct);
        // Only mutual friends can be tagged: nobody to hide in a post just written.
        return await _store.ToViewAsync(created.Post, authorId, [], ct);
    }

    public async Task<PostView> GetAsync(Guid postId, string viewerId, CancellationToken ct)
    {
        var post = await _access.RequireVisibleAsync(postId, viewerId, ct);
        return await _store.ToViewAsync(post, viewerId, await _blocked.ListAsync(viewerId, ct), ct);
    }

    public async Task DeleteAsync(Guid postId, string authorId, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var drinkId = await _store.DeleteAsync(postId, authorId, ct);
        await _events.DeletedAsync(postId, authorId, now, ct);
        await _drinkCounts.PublishAsync([drinkId], now, ct);
    }

    public async Task UntagAsync(Guid postId, string userId, CancellationToken ct)
    {
        if (await _store.UntagAsync(postId, userId, ct) is { } post)
        {
            await _events.UntaggedAsync(post, userId, _time.GetUtcNow(), ct);
        }
    }

    public async Task<PostPage> ListByAuthorAsync(string ownerId, string viewerId, PostCursor? before, int? limit, CancellationToken ct)
    {
        await _access.RequireCanSeeAuthorAsync(viewerId, ownerId, ct);
        var size = PostLimit.Clamp(limit);
        var posts = await _store.ListByAuthorAsync(ownerId, before, size, ct);
        return await _store.ToPageAsync(posts, size, viewerId, await _blocked.ListAsync(viewerId, ct), ct);
    }

    public async Task<PostPage> ListFeedAsync(string viewerId, PostCursor? before, int? limit, CancellationToken ct)
    {
        var size = PostLimit.Clamp(limit);
        var hidden = await _blocked.ListAsync(viewerId, ct);
        var posts = await _feed.ListAsync(viewerId, hidden, before, size, ct);
        return await _store.ToPageAsync(posts, size, viewerId, hidden, ct);
    }
}
