using Microsoft.AspNetCore.Http;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class ProfileStoreSubService : IProfileStoreSubService
{
    private readonly IProfileRepository _profiles;

    public ProfileStoreSubService(IProfileRepository profiles)
    {
        _profiles = profiles;
    }

    public async Task<ProfileView> GetAsync(string userId, CancellationToken ct)
    {
        var profile = await _profiles.GetAsync(userId, ct);
        if (profile is null)
        {
            throw new WineMatchException(ErrorCodes.ProfileNotFound, $"User {userId} has no profile.", StatusCodes.Status404NotFound);
        }

        return profile.ToView();
    }

    public async Task<ProfileView> SaveAsync(string userId, ProfileDraft draft, DateTimeOffset now, CancellationToken ct)
    {
        var saved = await _profiles.SaveAsync(Profile.Create(userId, draft, now), ct);
        return saved.ToView();
    }
}
