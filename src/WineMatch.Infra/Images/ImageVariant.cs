namespace WineMatch.Infra.Images;

/// <summary>One output of an upload, e.g. the full photo and a square thumbnail.</summary>
public sealed record ImageVariant(string Name, ImageFitMode Mode, int Size);
