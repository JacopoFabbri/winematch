namespace WineMatch.Api.Models.Events;

public sealed record DownloadedImage(byte[] Content, string ContentType);
