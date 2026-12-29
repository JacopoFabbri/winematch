namespace WineMatch.Api.SubServices.INT;

/// <summary>Downloads the label photo of an imported drink from its open source.</summary>
public interface ILabelImageDownloadSubService
{
    /// <summary>Null when the address is not an allowed https host or the image cannot be read.</summary>
    Task<byte[]?> DownloadAsync(string sourceUrl, CancellationToken ct);
}
