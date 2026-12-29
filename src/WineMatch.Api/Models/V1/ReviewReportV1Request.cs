namespace WineMatch.Api.Models.V1;

/// <summary>
/// <see cref="Decision"/>: "Dismiss" (nothing wrong), "Remove" (the content is deleted: photos, posts, comments,
/// events) or "Resolve" (the admin acted by hand, e.g. on the account).
/// </summary>
public sealed record ReviewReportV1Request(string? Decision);
