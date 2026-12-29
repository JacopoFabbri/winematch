namespace WineMatch.Api.Models.V1;

public sealed record InvitationPageResult(IReadOnlyList<InvitationResult> Items, int Page, int PageSize, int Total);
