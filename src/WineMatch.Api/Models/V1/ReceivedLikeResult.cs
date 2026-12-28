namespace WineMatch.Api.Models.V1;

public sealed record ReceivedLikeResult(ProfileResult Profile, IReadOnlyList<TopDrinkResult> Top, DateTimeOffset LikedAt);
