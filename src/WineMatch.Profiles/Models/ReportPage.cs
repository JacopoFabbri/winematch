namespace WineMatch.Profiles.Models;

public sealed record ReportPage(IReadOnlyList<Report> Items, int Page, int PageSize, int Total);
