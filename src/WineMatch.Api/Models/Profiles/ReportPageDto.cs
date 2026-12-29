namespace WineMatch.Api.Models.Profiles;

public sealed record ReportPageDto(IReadOnlyList<ReportDto> Items, int Page, int PageSize, int Total);
