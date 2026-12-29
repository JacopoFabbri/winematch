using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.Places;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.Social;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.IMPL;

public sealed class SocialV1Mapper : ISocialV1Mapper
{
    public RelationResult ToRelation(RelationDto relation)
    {
        return new RelationResult(relation.Outgoing, relation.Incoming, relation.CanSeePrivate);
    }

    public FollowCountsResult ToCounts(FollowCountsDto counts, bool isMe)
    {
        return new FollowCountsResult(counts.Followers, counts.Following, isMe ? counts.Requests : null);
    }

    public ProfileMatchResult ToMatch(ProfileMatchDto match)
    {
        return new ProfileMatchResult(match.UserId, match.DisplayName, match.CityName);
    }

    public FollowUserResult ToFollowUser(FollowUserDto user)
    {
        return new FollowUserResult(user.UserId, user.DisplayName, user.Since);
    }

    public FollowPageResult ToFollowPage(FollowPageDto page)
    {
        return new FollowPageResult(page.Items.Select(ToFollowUser).ToList(), page.Page, page.PageSize, page.Total);
    }

    public ProfilePhotoResult ToPhoto(string userId, ProfilePhotoDto photo)
    {
        return new ProfilePhotoResult(
            photo.Id,
            photo.Position,
            photo.Width,
            photo.Height,
            PhotoUrl(userId, photo.Id, PhotoLimits.Full),
            PhotoUrl(userId, photo.Id, PhotoLimits.Thumb));
    }

    public string? AvatarUrl(string userId, IReadOnlyList<ProfilePhotoDto> photos)
    {
        return photos.Count == 0 ? null : PhotoUrl(userId, photos[0].Id, PhotoLimits.Thumb);
    }

    public PostResult ToPost(PostDto post, IReadOnlyDictionary<string, string> names, IReadOnlyDictionary<string, string?> avatars, string viewerId)
    {
        var tagged = new List<PostUserResult>(post.TaggedUserIds.Count);
        foreach (var userId in post.TaggedUserIds)
        {
            tagged.Add(new PostUserResult(userId, names.GetValueOrDefault(userId), null));
        }

        var place = post.Place is { } p ? new PostPlaceResult(p.Id, p.Name, p.City, p.CountryCode, p.Latitude, p.Longitude) : null;
        return new PostResult(
            post.Id,
            new PostUserResult(post.AuthorId, names.GetValueOrDefault(post.AuthorId), avatars.GetValueOrDefault(post.AuthorId)),
            new PostDrinkResult(post.DrinkId, post.DrinkCategory, post.DrinkName, post.DrinkProducer),
            post.Vintage,
            post.Score,
            post.Text,
            place,
            tagged,
            $"/api/v1/posts/{post.Id:D}/photo",
            post.PhotoWidth,
            post.PhotoHeight,
            post.LikeCount,
            post.CommentCount,
            post.LikedByViewer,
            string.Equals(post.AuthorId, viewerId, StringComparison.Ordinal),
            post.CreatedAt);
    }

    public PostLikeResult ToLike(PostLikeStateDto state)
    {
        return new PostLikeResult(state.Liked, state.LikeCount);
    }

    public CommentResult ToComment(CommentDto comment, IReadOnlyDictionary<string, string> names, string viewerId, string postAuthorId)
    {
        var canDelete = string.Equals(comment.AuthorId, viewerId, StringComparison.Ordinal)
            || string.Equals(postAuthorId, viewerId, StringComparison.Ordinal);
        return new CommentResult(comment.Id, new PostUserResult(comment.AuthorId, names.GetValueOrDefault(comment.AuthorId), null), comment.Text, comment.CreatedAt, canDelete);
    }

    public CreatePostDto ToCreatePost(Guid postId, CreatePostV1Request request, StoredPhoto photo)
    {
        var place = request.Place is { } p ? new PostPlaceDto(p.Id, p.Name, p.City, p.CountryCode, p.Latitude, p.Longitude) : null;
        return new CreatePostDto(postId, request.DrinkId, request.Vintage, request.Score, request.Text, place, request.TaggedUserIds, photo.Width, photo.Height);
    }

    public VenueResult ToVenue(Venue venue)
    {
        return new VenueResult(venue.OsmId, venue.Name, venue.City, venue.CountryCode, venue.Latitude, venue.Longitude, venue.Kind);
    }

    private static string PhotoUrl(string userId, Guid photoId, string variant)
    {
        return $"/api/v1/profiles/{Uri.EscapeDataString(userId)}/photos/{photoId:D}/{variant}";
    }
}
