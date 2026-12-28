using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Services.IMPL;

public sealed class ProfileViewService : IProfileViewService
{
    private readonly IProfilesClient _profiles;
    private readonly IDiscoveryClient _discovery;
    private readonly IV1Mapper _mapper;
    private readonly TimeProvider _time;

    public ProfileViewService(IProfilesClient profiles, IDiscoveryClient discovery, IV1Mapper mapper, TimeProvider time)
    {
        _profiles = profiles;
        _discovery = discovery;
        _mapper = mapper;
        _time = time;
    }

    public async Task<ProfileResult> GetAsync(string userId, string viewerId, CancellationToken ct)
    {
        var profile = await _profiles.GetAsync(userId, ct);
        var card = await _profiles.SummaryAsync(userId, ct);
        var isMe = string.Equals(userId, viewerId, StringComparison.Ordinal);
        var result = _mapper.ToProfile(profile, card, isMe, Today());
        if (isMe)
        {
            return result;
        }

        var like = await _discovery.GetLikeStateAsync(viewerId, userId, ct);
        return result with { LikedByMe = like.Liked };
    }

    public async Task<ProfileResult> SaveAsync(string userId, SaveProfileV1Request request, CancellationToken ct)
    {
        var profile = await _profiles.SaveAsync(userId, _mapper.ToSaveProfile(request), ct);
        var card = await _profiles.SummaryAsync(userId, ct);
        return _mapper.ToProfile(profile, card, isMe: true, Today());
    }

    private DateOnly Today()
    {
        return DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
    }
}
