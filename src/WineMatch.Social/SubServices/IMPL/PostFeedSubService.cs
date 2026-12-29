using WineMatch.Social.Clients.INT;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.SubServices.IMPL;

public sealed class PostFeedSubService : IPostFeedSubService
{
    private readonly IPostRepository _posts;
    private readonly IProfilesClient _profiles;

    public PostFeedSubService(IPostRepository posts, IProfilesClient profiles)
    {
        _posts = posts;
        _profiles = profiles;
    }

    public async Task<IReadOnlyList<Post>> ListAsync(string viewerId, IReadOnlyList<string> hiddenUserIds, PostCursor? before, int limit, CancellationToken ct)
    {
        var following = await _profiles.ListFollowingIdsAsync(viewerId, ct);
        var authors = new List<string>(following.UserIds) { viewerId };
        return await _posts.ListFeedAsync(authors, viewerId, hiddenUserIds, before, limit, ct);
    }
}
