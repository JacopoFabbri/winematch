namespace WineMatch.Api.Models.V1;

/// <summary>
/// A profile as other users see it: the age, never the birth date. <see cref="BirthDate"/> is filled only for the
/// owner (<see cref="IsMe"/>), who edits it. <see cref="Gender"/>: "Man", "Woman", "NonBinary" or null.
/// <see cref="LikedByMe"/>: whether the viewer liked this taste card; null on the own profile and on lists.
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
    bool? LikedByMe = null);
