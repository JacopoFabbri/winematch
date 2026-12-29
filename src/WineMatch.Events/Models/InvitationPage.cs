namespace WineMatch.Events.Models;

public sealed record InvitationPage(IReadOnlyList<InvitationView> Items, int Page, int PageSize, int Total);
