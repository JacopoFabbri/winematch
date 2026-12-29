namespace WineMatch.Api.Models.Moderation;

/// <summary>What a report is about, read from the service that owns it: who published it and the text at that moment.</summary>
public sealed record ReportedContent(string TargetId, string? ParentId, string OwnerId, string? Excerpt);
