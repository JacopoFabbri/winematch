namespace WineMatch.Api.Models.Profiles;

/// <summary><see cref="Decision"/>: "Dismiss" or "ActionTaken".</summary>
public sealed record ReviewReportDto(string Decision, string ReviewerId);
