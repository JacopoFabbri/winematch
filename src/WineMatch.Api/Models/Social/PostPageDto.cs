namespace WineMatch.Api.Models.Social;

public sealed record PostPageDto(IReadOnlyList<PostDto> Items, PostCursorDto? Next);
