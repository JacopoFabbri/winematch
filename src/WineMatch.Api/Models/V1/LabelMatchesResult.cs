namespace WineMatch.Api.Models.V1;

/// <summary>Approved drinks only, best first; vintage and alcohol are null when the label does not show them.</summary>
public sealed record LabelMatchesResult(IReadOnlyList<LabelMatchItemResult> Items, int? Vintage, decimal? Abv);
