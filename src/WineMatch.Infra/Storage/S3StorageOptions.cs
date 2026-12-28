namespace WineMatch.Infra.Storage;

public sealed class S3StorageOptions
{
    /// <summary>Endpoint of an S3-compatible service; empty for AWS S3 (the region decides the endpoint).</summary>
    public string? ServiceUrl { get; set; }

    public string? Bucket { get; set; }

    /// <summary>Signing region: the AWS region, or "auto" for Cloudflare R2.</summary>
    public string Region { get; set; } = "us-east-1";

    public string? AccessKeyId { get; set; }

    public string? SecretAccessKey { get; set; }

    /// <summary>Size of the parts of a multipart upload, also the only buffer kept in memory.</summary>
    public int PartSizeBytes { get; set; } = 8 * 1024 * 1024;
}
