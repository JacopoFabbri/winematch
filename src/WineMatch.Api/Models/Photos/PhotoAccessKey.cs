namespace WineMatch.Api.Models.Photos;

/// <summary>Cache key of a positive photo access check: who looked at which photo.</summary>
public sealed record PhotoAccessKey(string ViewerId, Guid PhotoId);
