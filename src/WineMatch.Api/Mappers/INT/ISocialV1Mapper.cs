using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.Places;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.Social;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.INT;

/// <summary>Follows, personal photos, posts and comments between the internal DTOs and the v1 results.</summary>
public interface ISocialV1Mapper
{
    RelationResult ToRelation(RelationDto relation);

    FollowCountsResult ToCounts(FollowCountsDto counts, bool isMe);

    ProfileMatchResult ToMatch(ProfileMatchDto match);

    FollowUserResult ToFollowUser(FollowUserDto user);

    FollowPageResult ToFollowPage(FollowPageDto page);

    ProfilePhotoResult ToPhoto(string userId, ProfilePhotoDto photo);

    /// <summary>The thumbnail of the first photo; null without photos.</summary>
    string? AvatarUrl(string userId, IReadOnlyList<ProfilePhotoDto> photos);

    PostResult ToPost(PostDto post, IReadOnlyDictionary<string, string> names, IReadOnlyDictionary<string, string?> avatars, string viewerId);

    PostLikeResult ToLike(PostLikeStateDto state);

    CommentResult ToComment(CommentDto comment, IReadOnlyDictionary<string, string> names, string viewerId, string postAuthorId);

    CreatePostDto ToCreatePost(Guid postId, CreatePostV1Request request, StoredPhoto photo);

    VenueResult ToVenue(Venue venue);
}
