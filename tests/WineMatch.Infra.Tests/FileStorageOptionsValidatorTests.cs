using WineMatch.Infra.Storage;

namespace WineMatch.Infra.Tests;

public sealed class FileStorageOptionsValidatorTests
{
    private readonly FileStorageOptionsValidator _validator = new();

    [Fact]
    public void Local_WithoutRootPath_Fails()
    {
        var result = _validator.Validate(null, new FileStorageOptions { Driver = FileStorageDriver.Local });

        Assert.True(result.Failed);
    }

    [Fact]
    public void S3_WithoutBucketOrKeys_Fails_AndIgnoresTheLocalSettings()
    {
        var result = _validator.Validate(null, new FileStorageOptions { Driver = FileStorageDriver.S3 });

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, f => f.Contains("Bucket", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Failures!, f => f.Contains("RootPath", StringComparison.Ordinal));
    }

    [Fact]
    public void S3_Complete_Succeeds()
    {
        var options = new FileStorageOptions
        {
            Driver = FileStorageDriver.S3,
            S3 = new S3StorageOptions { ServiceUrl = "https://example.com", Bucket = "b", AccessKeyId = "k", SecretAccessKey = "s", Region = "auto" },
        };

        Assert.True(_validator.Validate(null, options).Succeeded);
    }
}
