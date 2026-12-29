namespace WineMatch.Api.Models.V1;

public sealed record ReportPageResult(IReadOnlyList<ReportResult> Items, int Page, int PageSize, int Total);
