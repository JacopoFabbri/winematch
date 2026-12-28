using Microsoft.Extensions.Options;

namespace WineMatch.Infra.Storage;

/// <summary>Checks only the settings of the chosen driver: a wrong configuration stops the start.</summary>
public sealed class FileStorageOptionsValidator : IValidateOptions<FileStorageOptions>
{
    /// <summary>S3 refuses parts smaller than 5 MiB (except the last one).</summary>
    private const int MinPartSizeBytes = 5 * 1024 * 1024;

    public ValidateOptionsResult Validate(string? name, FileStorageOptions options)
    {
        List<string> failures = [];
        switch (options.Driver)
        {
            case FileStorageDriver.Local:
                if (string.IsNullOrWhiteSpace(options.Local.RootPath))
                {
                    failures.Add("FileStorage:Local:RootPath is required with the Local driver.");
                }

                break;
            case FileStorageDriver.S3:
                AddS3Failures(options.S3, failures);
                break;
            default:
                failures.Add($"Unknown FileStorage:Driver '{options.Driver}'.");
                break;
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static void AddS3Failures(S3StorageOptions s3, List<string> failures)
    {
        if (string.IsNullOrWhiteSpace(s3.Bucket))
        {
            failures.Add("FileStorage:S3:Bucket is required with the S3 driver.");
        }

        if (string.IsNullOrWhiteSpace(s3.AccessKeyId) || string.IsNullOrWhiteSpace(s3.SecretAccessKey))
        {
            failures.Add("FileStorage:S3:AccessKeyId and FileStorage:S3:SecretAccessKey are required with the S3 driver.");
        }

        if (s3.ServiceUrl is { Length: > 0 } url && !Uri.TryCreate(url, UriKind.Absolute, out _))
        {
            failures.Add("FileStorage:S3:ServiceUrl must be an absolute URL.");
        }

        if (string.IsNullOrWhiteSpace(s3.Region))
        {
            failures.Add("FileStorage:S3:Region is required with the S3 driver.");
        }

        if (s3.PartSizeBytes < MinPartSizeBytes)
        {
            failures.Add($"FileStorage:S3:PartSizeBytes must be at least {MinPartSizeBytes}.");
        }
    }
}
