namespace WineMatch.Api.Models.V1;

/// <summary>Label photos given up after failed downloads, or put back in the queue by the request.</summary>
public sealed record LabelImageFailuresResult(int Count);
