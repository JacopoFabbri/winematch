using Amazon.Runtime;
using Amazon.S3;
using WineMatch.Infra.Storage.IMPL;
using WineMatch.Infra.Storage.INT;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace WineMatch.Infra.Storage;

public static class FileStorageServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IFileStorage"/> with the driver of <c>FileStorage:Driver</c>, validated at start.
    /// </summary>
    public static IServiceCollection AddFileStorage(this IServiceCollection services)
    {
        services.AddOptions<FileStorageOptions>()
            .BindConfiguration(FileStorageOptions.SectionName)
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<FileStorageOptions>, FileStorageOptionsValidator>();
        services.AddSingleton<IFileStorage>(CreateStorage);
        return services;
    }

    private static IFileStorage CreateStorage(IServiceProvider provider)
    {
        var options = provider.GetRequiredService<IOptions<FileStorageOptions>>().Value;
        return options.Driver switch
        {
            FileStorageDriver.S3 => new S3FileStorage(CreateS3Client(options.S3), options.S3),
            _ => new LocalFileStorage(options.Local.RootPath!),
        };
    }

    /// <summary>
    /// Path-style addressing and checksums only when required: services other than AWS do not support every
    /// virtual-host name or every new checksum.
    /// </summary>
    internal static AmazonS3Client CreateS3Client(S3StorageOptions s3)
    {
        var config = new AmazonS3Config
        {
            ForcePathStyle = true,
            AuthenticationRegion = s3.Region,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        };
        if (string.IsNullOrWhiteSpace(s3.ServiceUrl))
        {
            config.RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(s3.Region);
        }
        else
        {
            config.ServiceURL = s3.ServiceUrl;
        }

        return new AmazonS3Client(new BasicAWSCredentials(s3.AccessKeyId, s3.SecretAccessKey), config);
    }
}
