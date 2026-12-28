namespace WineMatch.Api.Models.Profiles;

public sealed record ProfilePhotoDto(Guid Id, int Position, int Width, int Height, DateTimeOffset CreatedAt);
