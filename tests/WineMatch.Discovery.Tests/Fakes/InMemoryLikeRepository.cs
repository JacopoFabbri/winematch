using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;

namespace WineMatch.Discovery.Tests.Fakes;

public sealed class InMemoryLikeRepository : ILikeRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<(string From, string To), TasteLike> _likes = [];

    public Task<bool> AddAsync(TasteLike tasteLike, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_likes.TryAdd((tasteLike.FromUserId, tasteLike.ToUserId), tasteLike));
        }
    }

    public Task<bool> RemoveAsync(string fromUserId, string toUserId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_likes.Remove((fromUserId, toUserId)));
        }
    }

    public Task<bool> ExistsAsync(string fromUserId, string toUserId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_likes.ContainsKey((fromUserId, toUserId)));
        }
    }

    public Task<ReceivedLikePage> ListReceivedAsync(string userId, PageRequest page, CancellationToken ct)
    {
        lock (_gate)
        {
            var received = _likes.Values.Where(l => l.ToUserId == userId).OrderByDescending(l => l.CreatedAt).ThenBy(l => l.FromUserId, StringComparer.Ordinal).ToList();
            var items = received.Skip(page.Skip).Take(page.PageSize).Select(l => l.ToReceived()).ToList();
            return Task.FromResult(new ReceivedLikePage(items, page.Page, page.PageSize, received.Count));
        }
    }

    public Task<int> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var keys = _likes.Keys.Where(k => k.From == userId || k.To == userId).ToList();
            foreach (var key in keys)
            {
                _likes.Remove(key);
            }

            return Task.FromResult(keys.Count);
        }
    }
}
