using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Models;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Notifications.Tests.Fakes;

/// <summary>Profiles in memory: unknown users fail with PROFILE_NOT_FOUND (404), as DownstreamClient would throw.</summary>
public sealed class FakeProfilesClient : IProfilesClient
{
    private readonly ConcurrentDictionary<string, string> _names = new(StringComparer.Ordinal);

    public void Add(string userId, string displayName)
    {
        _names[userId] = displayName;
    }

    public Task<ProfileName> GetAsync(string userId, CancellationToken ct)
    {
        if (_names.TryGetValue(userId, out var name))
        {
            return Task.FromResult(new ProfileName(userId, name));
        }

        throw new WineMatchException(ErrorCodes.ProfileNotFound, "No profile (test).", StatusCodes.Status404NotFound);
    }
}
