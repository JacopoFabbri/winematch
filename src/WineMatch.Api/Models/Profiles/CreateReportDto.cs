namespace WineMatch.Api.Models.Profiles;

/// <summary>Target type and reason are the names of the enums of Profiles, checked by the gateway first.</summary>
public sealed record CreateReportDto(
    Guid Id,
    string ReporterId,
    string TargetType,
    string? TargetId,
    string? ParentId,
    string? OwnerId,
    string Reason,
    string? Note,
    string? Excerpt,
    string? Evidence);
