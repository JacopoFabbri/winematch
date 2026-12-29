using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;

namespace WineMatch.Social.Tests.Fakes;

/// <summary>Posts, tags, likes and comments in memory, with the same ordering and cascade as the Postgres repositories.</summary>
public sealed class InMemorySocialStore : IPostRepository, IPostLikeRepository, IPostCommentRepository, IDrinkCountRepository
{
    private readonly object _gate = new();
    private readonly List<Post> _posts = [];
    private readonly List<PostTag> _tags = [];
    private readonly List<PostLike> _likes = [];
    private readonly List<PostComment> _comments = [];

    public Task<bool> TryAddAsync(Post post, IReadOnlyList<string> taggedUserIds, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_posts.Exists(p => p.Id == post.Id))
            {
                return Task.FromResult(false);
            }

            _posts.Add(post);
            _tags.AddRange(taggedUserIds.Select(u => PostTag.Create(post.Id, u)));
            return Task.FromResult(true);
        }
    }

    public Task<Post?> GetAsync(Guid postId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_posts.Find(p => p.Id == postId));
        }
    }

    public Task<bool> IsTaggedAsync(Guid postId, string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_tags.Exists(t => t.PostId == postId && t.UserId == userId));
        }
    }

    public Task<bool> RemoveTagAsync(Guid postId, string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_tags.RemoveAll(t => t.PostId == postId && t.UserId == userId) > 0);
        }
    }

    public Task<IReadOnlyList<PostTag>> ListTagsAsync(IReadOnlyList<Guid> postIds, IReadOnlyList<string> hiddenUserIds, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<PostTag> tags = _tags.Where(t => postIds.Contains(t.PostId) && !hiddenUserIds.Contains(t.UserId)).OrderBy(t => t.UserId, StringComparer.Ordinal).ToList();
            return Task.FromResult(tags);
        }
    }

    public Task<IReadOnlyList<PostStats>> ListStatsAsync(IReadOnlyList<Guid> postIds, string viewerId, IReadOnlyList<string> hiddenUserIds, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<PostStats> stats = postIds
                .Select(id => new PostStats(id, _likes.Count(l => l.PostId == id), _comments.Count(c => c.PostId == id && !hiddenUserIds.Contains(c.AuthorId)), _likes.Exists(l => l.PostId == id && l.UserId == viewerId)))
                .ToList();
            return Task.FromResult(stats);
        }
    }

    public Task<IReadOnlyList<Post>> ListByAuthorAsync(string authorId, PostCursor? before, int limit, CancellationToken ct)
    {
        return Task.FromResult<IReadOnlyList<Post>>(Page(p => p.AuthorId == authorId, before, limit));
    }

    public Task<IReadOnlyList<Post>> ListFeedAsync(IReadOnlyList<string> authorIds, string viewerId, IReadOnlyList<string> hiddenUserIds, PostCursor? before, int limit, CancellationToken ct)
    {
        return Task.FromResult<IReadOnlyList<Post>>(Page(p => !hiddenUserIds.Contains(p.AuthorId) && (authorIds.Contains(p.AuthorId) || _tags.Exists(t => t.PostId == p.Id && t.UserId == viewerId)), before, limit));
    }

    Task<bool> IPostRepository.DeleteAsync(Guid postId, string authorId, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_posts.RemoveAll(p => p.Id == postId && p.AuthorId == authorId) == 0)
            {
                return Task.FromResult(false);
            }

            Cascade([postId]);
            return Task.FromResult(true);
        }
    }

    public Task<DeletedUserPosts> DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var ids = _posts.Where(p => p.AuthorId == userId).Select(p => p.Id).ToList();
            var tags = _tags.RemoveAll(t => t.UserId == userId);
            var posts = _posts.RemoveAll(p => p.AuthorId == userId);
            Cascade(ids);
            return Task.FromResult(new DeletedUserPosts(posts, tags, ids));
        }
    }

    public Task<bool> TryAddAsync(PostLike postLike, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_likes.Exists(l => l.PostId == postLike.PostId && l.UserId == postLike.UserId))
            {
                return Task.FromResult(false);
            }

            _likes.Add(postLike);
            return Task.FromResult(true);
        }
    }

    Task<bool> IPostLikeRepository.DeleteAsync(Guid postId, string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_likes.RemoveAll(l => l.PostId == postId && l.UserId == userId) > 0);
        }
    }

    public Task<int> CountAsync(Guid postId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_likes.Count(l => l.PostId == postId));
        }
    }

    Task<int> IPostLikeRepository.DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_likes.RemoveAll(l => l.UserId == userId));
        }
    }

    public Task<bool> TryAddAsync(PostComment comment, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_comments.Exists(c => c.Id == comment.Id))
            {
                return Task.FromResult(false);
            }

            _comments.Add(comment);
            return Task.FromResult(true);
        }
    }

    Task<PostComment?> IPostCommentRepository.GetAsync(Guid commentId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_comments.Find(c => c.Id == commentId));
        }
    }

    public Task<(IReadOnlyList<PostComment> Items, int Total)> ListAsync(Guid postId, IReadOnlyList<string> hiddenUserIds, PageRequest page, CancellationToken ct)
    {
        lock (_gate)
        {
            var all = _comments.Where(c => c.PostId == postId && !hiddenUserIds.Contains(c.AuthorId)).OrderBy(c => c.CreatedAt).ThenBy(c => c.Id).ToList();
            IReadOnlyList<PostComment> items = all.Skip(page.Skip).Take(page.PageSize).ToList();
            return Task.FromResult((items, all.Count));
        }
    }

    Task<bool> IPostCommentRepository.DeleteAsync(Guid commentId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_comments.RemoveAll(c => c.Id == commentId) > 0);
        }
    }

    Task<int> IPostCommentRepository.DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_comments.RemoveAll(c => c.AuthorId == userId));
        }
    }

    private List<Post> Page(Func<Post, bool> filter, PostCursor? before, int limit)
    {
        lock (_gate)
        {
            return _posts
                .Where(filter)
                .Where(p => before is null || p.CreatedAt < before.At || (p.CreatedAt == before.At && p.Id.CompareTo(before.Id) < 0))
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(limit)
                .ToList();
        }
    }

    private void Cascade(IReadOnlyList<Guid> postIds)
    {
        _tags.RemoveAll(t => postIds.Contains(t.PostId));
        _likes.RemoveAll(l => postIds.Contains(l.PostId));
        _comments.RemoveAll(c => postIds.Contains(c.PostId));
    }

    Task<int> IDrinkCountRepository.CountAsync(Guid drinkId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_posts.Count(x => x.DrinkId == drinkId));
        }
    }

    public Task<IReadOnlyList<DrinkCount>> CountAllAsync(CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<DrinkCount> counts = [.. _posts.GroupBy(x => x.DrinkId).Select(g => new DrinkCount(g.Key, g.Count()))];
            return Task.FromResult(counts);
        }
    }

    public Task<IReadOnlyList<Guid>> ListDrinkIdsAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<Guid> ids = [.. _posts.Where(x => x.AuthorId == userId).Select(x => x.DrinkId).Distinct()];
            return Task.FromResult(ids);
        }
    }
}
