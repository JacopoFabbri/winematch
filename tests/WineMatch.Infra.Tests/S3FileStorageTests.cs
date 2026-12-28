using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using WineMatch.Infra.Storage;
using WineMatch.Infra.Storage.IMPL;
using WineMatch.Infra.Storage.INT;

namespace WineMatch.Infra.Tests;

/// <summary>The S3 driver against SeaweedFS (S3-compatible). Skipped when Docker is not available.</summary>
public sealed class S3FileStorageTests(SeaweedFixture seaweed) : FileStorageContractTests, IClassFixture<SeaweedFixture>
{
    protected override int PartSizeBytes => SeaweedFixture.MinPartSize;

    protected override IFileStorage Storage()
    {
        Assert.SkipWhen(seaweed.Options is null, "Docker is not available: S3 storage tests skipped.");
        return new S3FileStorage(FileStorageServiceCollectionExtensions.CreateS3Client(seaweed.Options!), seaweed.Options!);
    }
}

/// <summary>One SeaweedFS container and bucket for all the S3 tests of a run.</summary>
public sealed class SeaweedFixture : IAsyncLifetime
{
    /// <summary>The smallest part S3 accepts, so the multipart path runs with little data.</summary>
    public const int MinPartSize = 5 * 1024 * 1024;

    private const int S3Port = 8333;
    private const string AccessKey = "test-access";
    private const string SecretKey = "test-secret";
    private const string Bucket = "contract-tests";

    private IContainer? _seaweed;

    /// <summary>Null when Docker is not available.</summary>
    public S3StorageOptions? Options { get; private set; }

    public async ValueTask InitializeAsync()
    {
        try
        {
            _seaweed = new ContainerBuilder("chrislusf/seaweedfs:4.56")
                .WithCommand("server", "-s3", "-dir=/data")
                .WithEnvironment("AWS_ACCESS_KEY_ID", AccessKey)
                .WithEnvironment("AWS_SECRET_ACCESS_KEY", SecretKey)
                .WithPortBinding(S3Port, true)
                .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(S3Port).ForPath("/healthz")))
                .Build();
            await _seaweed.StartAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _seaweed = null;
            return;
        }

        Options = new S3StorageOptions
        {
            ServiceUrl = $"http://{_seaweed.Hostname}:{_seaweed.GetMappedPublicPort(S3Port)}",
            Bucket = Bucket,
            AccessKeyId = AccessKey,
            SecretAccessKey = SecretKey,
            PartSizeBytes = MinPartSize,
        };
        using var client = FileStorageServiceCollectionExtensions.CreateS3Client(Options);
        await client.PutBucketAsync(Bucket);
    }

    public async ValueTask DisposeAsync()
    {
        if (_seaweed is not null)
        {
            await _seaweed.DisposeAsync();
        }
    }
}
