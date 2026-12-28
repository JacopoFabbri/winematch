namespace WineMatch.Api.Models.Discovery;

public sealed record ReceivedLikePageDto(IReadOnlyList<ReceivedLikeDto> Items, int Page, int PageSize, int Total);
