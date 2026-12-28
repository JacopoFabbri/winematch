namespace WineMatch.Api.Models.Profiles;

/// <summary>A profile with the counts of its card and the top drinks of each category.</summary>
public sealed record ProfileCardDto(ProfileDto Profile, TasteCardSummaryDto Counts, IReadOnlyList<RankedDrinkDto> Top);
