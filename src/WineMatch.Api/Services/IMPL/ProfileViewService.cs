using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.Services.IMPL;

public sealed class ProfileViewService : IProfileViewService
{
    private readonly IProfilesClient _profiles;
    private readonly IDiscoveryClient _discovery;
    private readonly IV1Mapper _mapper;
    private readonly ISocialV1Mapper _social;
    private readonly IBlockCheckSubService _blocks;
    private readonly TimeProvider _time;

    public ProfileViewService(IProfilesClient profiles, IDiscoveryClient discovery, IV1Mapper mapper, ISocialV1Mapper social, IBlockCheckSubService blocks, TimeProvider time)
    {
        _blocks = blocks;
        _profiles = profiles;
        _discovery = discovery;
        _mapper = mapper;
        _social = social;
        _time = time;
    }

    public async Task<ProfileResult> GetAsync(string userId, string viewerId, CancellationToken ct)
    {
        if (!string.Equals(userId, viewerId, StringComparison.Ordinal))
        {
            await _blocks.EnsureNotBlockedAsync(viewerId, userId, ct);
        }

        var profile = await _profiles.GetAsync(userId, ct);
        var card = await _profiles.SummaryAsync(userId, ct);
        var isMe = string.Equals(userId, viewerId, StringComparison.Ordinal);
        var result = _mapper.ToProfile(profile, card, isMe, Today());
        if (isMe)
        {
            return await WithFollowsAsync(result, userId, true, ct);
        }

        var like = await _discovery.GetLikeStateAsync(viewerId, userId, ct);
        var relation = await _profiles.GetRelationAsync(viewerId, userId, ct);
        result = result with { LikedByMe = like.Liked, Relation = _social.ToRelation(relation) };
        return await WithFollowsAsync(result, userId, relation.CanSeePrivate, ct);
    }

    public async Task<ProfileResult> SaveAsync(string userId, SaveProfileV1Request request, CancellationToken ct)
    {
        var profile = await _profiles.SaveAsync(userId, _mapper.ToSaveProfile(request), ct);
        var card = await _profiles.SummaryAsync(userId, ct);
        return await WithFollowsAsync(_mapper.ToProfile(profile, card, isMe: true, Today()), userId, true, ct);
    }

    /// <summary>Counts for everyone; the personal photos only for the owner and the accepted followers.</summary>
    private async Task<ProfileResult> WithFollowsAsync(ProfileResult result, string userId, bool canSeePrivate, CancellationToken ct)
    {
        var counts = _social.ToCounts(await _profiles.CountFollowsAsync(userId, ct), result.IsMe);
        if (!canSeePrivate)
        {
            return result with { Follows = counts };
        }

        var photos = await _profiles.ListPhotosAsync(userId, ct);
        var views = new List<ProfilePhotoResult>(photos.Count);
        foreach (var photo in photos)
        {
            views.Add(_social.ToPhoto(userId, photo));
        }

        return result with { Follows = counts, Photos = views, AvatarUrl = _social.AvatarUrl(userId, photos) };
    }

    private DateOnly Today()
    {
        return DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
    }
}
