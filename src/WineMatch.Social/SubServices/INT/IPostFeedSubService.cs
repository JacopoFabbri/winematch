using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

public interface IPostFeedSubService
{
    /// <summary>The viewer's posts, those of the users they follow (accepted) and those they are tagged in, except the posts of <paramref name="hiddenUserIds"/> (blocks).</summary>
    Task<IReadOnlyList<Post>> ListAsync(string viewerId, IReadOnlyList<string> hiddenUserIds, PostCursor? before, int limit, CancellationToken ct);
}
