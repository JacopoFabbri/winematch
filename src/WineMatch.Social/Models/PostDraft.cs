namespace WineMatch.Social.Models;

/// <summary>A create request after validation: trimmed text, distinct tags.</summary>
public sealed record PostDraft(
    Guid Id,
    Guid DrinkId,
    int? Vintage,
    int? Score,
    string? Text,
    PostPlace? Place,
    IReadOnlyList<string> TaggedUserIds,
    int PhotoWidth,
    int PhotoHeight);
