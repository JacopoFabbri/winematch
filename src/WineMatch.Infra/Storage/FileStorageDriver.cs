namespace WineMatch.Infra.Storage;

public enum FileStorageDriver
{
    /// <summary>A folder of the machine (a persistent volume in a container).</summary>
    Local,

    /// <summary>An S3-compatible bucket (AWS S3, Cloudflare R2, Backblaze B2, SeaweedFS, ...).</summary>
    S3,
}
