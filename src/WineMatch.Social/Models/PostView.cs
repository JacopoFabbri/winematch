using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Social.Models;

public sealed record PostView(
    Guid Id,
    string AuthorId,
    Guid DrinkId,
    DrinkCategory DrinkCategory,
    string DrinkName,
    string? DrinkProducer,
    int? Vintage,
    int? Score,
    string? Text,
    PostPlace? Place,
    IReadOnlyList<string> TaggedUserIds,
    int PhotoWidth,
    int PhotoHeight,
    int LikeCount,
    int CommentCount,
    bool LikedByViewer,
    DateTimeOffset CreatedAt)
{
    public static PostView Create(Post post, IReadOnlyList<string> tags, PostStats? stats)
    {
        return new PostView(
            post.Id,
            post.AuthorId,
            post.DrinkId,
            post.DrinkCategory,
            post.DrinkName,
            post.DrinkProducer,
            post.Vintage,
            post.Score,
            post.Text,
            post.Place,
            tags,
            post.PhotoWidth,
            post.PhotoHeight,
            stats?.Likes ?? 0,
            stats?.Comments ?? 0,
            stats?.LikedByViewer ?? false,
            post.CreatedAt);
    }
}
