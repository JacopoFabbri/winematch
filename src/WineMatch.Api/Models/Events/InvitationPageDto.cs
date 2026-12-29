namespace WineMatch.Api.Models.Events;

public sealed record InvitationPageDto(IReadOnlyList<InvitationDto> Items, int Page, int PageSize, int Total);
