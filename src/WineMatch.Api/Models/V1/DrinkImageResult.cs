namespace WineMatch.Api.Models.V1;

/// <summary>
/// The label photo of a drink. <see cref="Credit"/>, <see cref="License"/> and <see cref="SourceUrl"/> are set for the
/// photos copied from an open source (Open Food Facts, Wikimedia Commons), whose licences ask for the attribution.
/// </summary>
public sealed record DrinkImageResult(string Url, string ThumbUrl, string? Credit, string? License, string? SourceUrl);
