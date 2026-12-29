namespace WineMatch.Api.Models.Events;

/// <summary>What the Open Graph tags of a page say; every field may be missing.</summary>
public sealed record ImportedPage(string? Title, string? Description, string? ImageUrl);
