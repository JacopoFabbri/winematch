namespace WineMatch.Api.SubServices.INT;

/// <summary>
/// Who may load a photo file: personal photos only the owner and the accepted followers, post photos whoever sees the
/// post. Positive answers are cached for a minute (an unfollow shows within that time); negative ones never.
/// </summary>
public interface IPhotoAccessSubService
{
    /// <summary>Throws PROFILE_PHOTO_NOT_FOUND (404) also when the viewer may not see it.</summary>
    Task RequireProfilePhotoAsync(string viewerId, string ownerId, Guid photoId, CancellationToken ct);

    /// <summary>The viewer sees the event and the photo is one of its photos; otherwise EVENT_NOT_FOUND.</summary>
    Task RequireEventPhotoAsync(string viewerId, Guid eventId, Guid photoId, CancellationToken ct);

    /// <summary>
    /// The viewer sees the drink and this is its label photo; otherwise DRINK_LABEL_NOT_FOUND. The answer for a listed
    /// drink is the same for everybody, so it is cached once for all the viewers.
    /// </summary>
    Task RequireLabelAsync(string viewerId, bool isAdmin, Guid drinkId, Guid imageId, CancellationToken ct);

    /// <summary>Throws POST_NOT_FOUND (404) also when the viewer may not see it.</summary>
    Task RequirePostAsync(string viewerId, Guid postId, CancellationToken ct);

    /// <summary>The viewer may have lost the post (tag removed): the next photo request asks Social again.</summary>
    void ForgetPost(string viewerId, Guid postId);
}
