namespace WineMatch.Api.Models.V1;

/// <summary>
/// A profile as other users see it: the age, never the birth date. <see cref="BirthDate"/> is filled only for the
/// owner (<see cref="IsMe"/>), who edits it. <see cref="Gender"/>: "Man", "Woman", "NonBinary" or null.
/// <see cref="LikedByMe"/>: whether the viewer liked this taste card; null on the own profile and on lists.
/// <see cref="Relation"/>: the follow state between viewer and profile (null on the own profile and on lists);
/// <see cref="Photos"/> and <see cref="AvatarUrl"/> only for the owner and the accepted followers (null otherwise).
/// </summary>
public sealed record ProfileResult(
    string UserId,
    string DisplayName,
    int Age,
    DateOnly? BirthDate,
    string? Gender,
    CityResult City,
    string? Bio,
    bool IsMe,
    TasteCardSummaryResult Card,
    bool? LikedByMe = null,
    RelationResult? Relation = null,
    FollowCountsResult? Follows = null,
    IReadOnlyList<ProfilePhotoResult>? Photos = null,
    string? AvatarUrl = null);
