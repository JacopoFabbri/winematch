namespace WineMatch.Infra.Storage;

/// <summary>Where files are stored. Configuration section <c>FileStorage</c>.</summary>
/// <example>
/// <code>
/// FileStorage__Driver=Local
/// FileStorage__Local__RootPath=/uploads
///
/// FileStorage__Driver=S3
/// FileStorage__S3__ServiceUrl=https://&lt;account&gt;.r2.cloudflarestorage.com
/// FileStorage__S3__Bucket=uploads
/// FileStorage__S3__Region=auto
/// FileStorage__S3__AccessKeyId=...      (secret)
/// FileStorage__S3__SecretAccessKey=...  (secret)
/// </code>
/// </example>
public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    public FileStorageDriver Driver { get; set; } = FileStorageDriver.Local;

    public LocalStorageOptions Local { get; set; } = new();

    public S3StorageOptions S3 { get; set; } = new();
}
