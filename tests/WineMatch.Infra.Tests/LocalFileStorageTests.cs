using WineMatch.Infra.Storage.IMPL;
using WineMatch.Infra.Storage.INT;

namespace WineMatch.Infra.Tests;

public sealed class LocalFileStorageTests : FileStorageContractTests, IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "infra-storage-tests", Guid.NewGuid().ToString("N"));

    protected override IFileStorage Storage() => new LocalFileStorage(_root);

    [Fact]
    public async Task Put_LeavesNoTemporaryFiles()
    {
        var storage = Storage();

        await storage.PutAsync("clean/file.txt", new MemoryStream([1, 2, 3]), "text/plain", Ct);

        var files = Directory.GetFiles(Path.Combine(_root, "clean")).Select(Path.GetFileName).Order();
        Assert.Equal(["file.txt", "file.txt.meta"], files);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
