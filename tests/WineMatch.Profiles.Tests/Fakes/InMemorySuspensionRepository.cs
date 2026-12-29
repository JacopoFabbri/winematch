using System.Collections.Concurrent;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Tests.Fakes;

public sealed class InMemorySuspensionRepository : ISuspensionRepository
{
    private readonly ConcurrentDictionary<string, Suspension> _suspensions = new(StringComparer.Ordinal);

    public Task<bool> TryAddAsync(Suspension suspension, CancellationToken ct)
    {
        return Task.FromResult(_suspensions.TryAdd(suspension.UserId, suspension));
    }

    public Task<IReadOnlyList<string>> ListSuspendedAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        return Task.FromResult<IReadOnlyList<string>>(userIds.Where(_suspensions.ContainsKey).ToList());
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(_suspensions.TryRemove(userId, out _) ? 1 : 0);
    }
}
