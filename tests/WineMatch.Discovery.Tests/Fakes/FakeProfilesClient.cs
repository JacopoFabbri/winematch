using Microsoft.AspNetCore.Http;
using WineMatch.Discovery.Clients.INT;
using WineMatch.Discovery.Models;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Discovery.Tests.Fakes;

/// <summary>Profiles in memory: unknown users fail with PROFILE_NOT_FOUND (404), as DownstreamClient would throw.</summary>
public sealed class FakeProfilesClient : IProfilesClient
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, ProfileSnapshot> _snapshots = new(StringComparer.Ordinal);

    public int ChangePageCalls { get; private set; }

    public void Put(ProfileSnapshot snapshot)
    {
        lock (_gate)
        {
            _snapshots[snapshot.UserId] = snapshot;
        }
    }

    public void Remove(string userId)
    {
        lock (_gate)
        {
            _snapshots.Remove(userId);
        }
    }

    public Task<ProfileSnapshot> GetSnapshotAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_snapshots.TryGetValue(userId, out var snapshot))
            {
                return Task.FromResult(snapshot);
            }
        }

        throw new WineMatchException(ErrorCodes.ProfileNotFound, $"User {userId} has no profile.", StatusCodes.Status404NotFound);
    }

    public Task<ProfileSnapshotPage> ListChangesAsync(SyncCursor after, int limit, CancellationToken ct)
    {
        lock (_gate)
        {
            ChangePageCalls++;
            var page = _snapshots.Values
                .Where(s => s.ChangedAt > after.ChangedAt || (s.ChangedAt == after.ChangedAt && string.CompareOrdinal(s.UserId, after.UserId) > 0))
                .OrderBy(s => s.ChangedAt)
                .ThenBy(s => s.UserId, StringComparer.Ordinal)
                .Take(limit)
                .ToList();
            return Task.FromResult(new ProfileSnapshotPage(page));
        }
    }
}
