namespace WineMatch.Social.Models;

/// <summary>
/// Everything this service keeps about a user, for the copy of the data the user can download (GDPR portability):
/// The posts and comments the user wrote, the likes the user gave, the tags of the user in posts.
/// </summary>
public sealed record UserDataExport(
    IReadOnlyList<Post> Posts,
    IReadOnlyList<PostComment> Comments,
    IReadOnlyList<PostLike> Likes,
    IReadOnlyList<PostTag> Tags);
