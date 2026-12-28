namespace WineMatch.Api.Models.V1;

/// <summary><see cref="Requests"/> (pending requests) only on the own profile.</summary>
public sealed record FollowCountsResult(int Followers, int Following, int? Requests);
