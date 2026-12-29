namespace WineMatch.Api.Models.Social;

/// <summary>What Social deleted for a user; the gateway deletes the photos of <see cref="PostIds"/>.</summary>
public sealed record SocialUserDataDto(IReadOnlyList<Guid> PostIds);
