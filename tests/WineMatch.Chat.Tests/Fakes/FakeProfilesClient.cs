using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using WineMatch.Chat.Clients.INT;
using WineMatch.Chat.Models;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.Tests.Fakes;

/// <summary>Profiles in memory: unknown users fail with PROFILE_NOT_FOUND (404), as DownstreamClient would throw.</summary>
public sealed class FakeProfilesClient : IProfilesClient
{
    private readonly ConcurrentDictionary<string, byte> _users = new(StringComparer.Ordinal);

    public void Add(string userId)
    {
        _users[userId] = 0;
    }

    public Task<ProfileRef> GetAsync(string userId, CancellationToken ct)
    {
        if (_users.ContainsKey(userId))
        {
            return Task.FromResult(new ProfileRef(userId));
        }

        throw new WineMatchException(ErrorCodes.ProfileNotFound, "No profile (test).", StatusCodes.Status404NotFound);
    }
}
