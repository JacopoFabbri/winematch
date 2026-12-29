namespace WineMatch.Api.Models.Events;

/// <summary>Photos per event: the limit of Events, checked by the gateway before it writes a file.</summary>
public sealed record EventUploadReaderLimits
{
    public const int MaxPhotos = 6;
}
