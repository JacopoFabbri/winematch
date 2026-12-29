namespace WineMatch.Api.Models.V1;

/// <summary>
/// What the preview of the link says (Open Graph). <see cref="Found"/> false: nothing could be read, the user fills
/// in the form. <see cref="ImageDataUrl"/> is the preview image as a <c>data:</c> URL, ready for the photo picker.
/// </summary>
public sealed record ImportedEventResult(bool Found, string? Title, string? Description, string? ImageDataUrl, string SourceUrl);
