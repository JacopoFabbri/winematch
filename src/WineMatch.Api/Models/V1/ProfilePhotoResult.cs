namespace WineMatch.Api.Models.V1;

/// <summary>A personal photo: <see cref="Position"/> 0 is the avatar. The URLs never change (cache forever).</summary>
public sealed record ProfilePhotoResult(Guid Id, int Position, int Width, int Height, string Url, string ThumbUrl);
