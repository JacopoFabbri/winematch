using System.Text;
using WineMatch.Infra.Storage.INT;

namespace WineMatch.Infra.Tests;

/// <summary>The behaviour every <see cref="IFileStorage"/> driver must have. One subclass per driver.</summary>
public abstract class FileStorageContractTests
{
    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>The driver under test; skips the test when its backend is not available.</summary>
    protected abstract IFileStorage Storage();

    /// <summary>Part size of the driver: an unknown-length upload larger than this uses more than one part.</summary>
    protected virtual int PartSizeBytes => 64 * 1024;

    [Fact]
    public async Task Put_ThenOpenRead_ReturnsTheBytesAndTheContentType()
    {
        var storage = Storage();

        await storage.PutAsync("a/b/file.txt", Text("hello"), "text/plain", Ct);
        await using var file = await storage.OpenReadAsync("a/b/file.txt", Ct);

        Assert.NotNull(file);
        Assert.Equal("text/plain", file.ContentType);
        Assert.Equal(5, file.Length);
        Assert.Equal("hello", await ReadAsync(file.Content));
    }

    [Fact]
    public async Task Put_SameKey_ReplacesTheFile()
    {
        var storage = Storage();

        await storage.PutAsync("replace/file.bin", Text("first"), "application/octet-stream", Ct);
        await storage.PutAsync("replace/file.bin", Text("second!"), "image/webp", Ct);
        await using var file = await storage.OpenReadAsync("replace/file.bin", Ct);

        Assert.Equal("second!", await ReadAsync(file!.Content));
        Assert.Equal("image/webp", file.ContentType);
    }

    [Fact]
    public async Task OpenRead_MissingKey_ReturnsNull()
    {
        Assert.Null(await Storage().OpenReadAsync("missing/file.txt", Ct));
    }

    [Fact]
    public async Task Delete_RemovesTheFile_AndIsIdempotent()
    {
        var storage = Storage();
        await storage.PutAsync("delete/file.txt", Text("x"), "text/plain", Ct);

        await storage.DeleteAsync("delete/file.txt", Ct);
        await storage.DeleteAsync("delete/file.txt", Ct);
        await storage.DeleteAsync("never/existed.txt", Ct);

        Assert.False(await storage.ExistsAsync("delete/file.txt", Ct));
        Assert.Null(await storage.OpenReadAsync("delete/file.txt", Ct));
    }

    [Fact]
    public async Task Exists_TellsStoredFromMissing()
    {
        var storage = Storage();
        await storage.PutAsync("exists/file.txt", Text("x"), "text/plain", Ct);

        Assert.True(await storage.ExistsAsync("exists/file.txt", Ct));
        Assert.False(await storage.ExistsAsync("exists/other.txt", Ct));
    }

    [Theory]
    [InlineData("../escape.txt")]
    [InlineData("a/../../escape.txt")]
    [InlineData("/absolute.txt")]
    [InlineData("a//b.txt")]
    [InlineData("Upper.txt")]
    [InlineData("back\\slash.txt")]
    [InlineData("file.txt.meta")]
    public async Task InvalidKey_IsRefused(string key)
    {
        var storage = Storage();

        await Assert.ThrowsAsync<ArgumentException>(() => storage.PutAsync(key, Text("x"), "text/plain", Ct));
        await Assert.ThrowsAsync<ArgumentException>(() => storage.OpenReadAsync(key, Ct));
        await Assert.ThrowsAsync<ArgumentException>(() => storage.DeleteAsync(key, Ct));
    }

    [Fact]
    public async Task Put_StreamOfUnknownLength_LargerThanOnePart_IsStoredWhole()
    {
        var storage = Storage();
        var bytes = new byte[(PartSizeBytes * 2) + 123];
        new Random(42).NextBytes(bytes);

        await storage.PutAsync("big/file.bin", new UnknownLengthStream(bytes), "application/octet-stream", Ct);
        await using var file = await storage.OpenReadAsync("big/file.bin", Ct);

        Assert.Equal(bytes.Length, file!.Length);
        using var copy = new MemoryStream();
        await file.Content.CopyToAsync(copy, Ct);
        Assert.Equal(bytes, copy.ToArray());
    }

    [Fact]
    public async Task Put_SmallStreamOfUnknownLength_IsStored()
    {
        var storage = Storage();

        await storage.PutAsync("small/file.txt", new UnknownLengthStream(Encoding.UTF8.GetBytes("tiny")), "text/plain", Ct);
        await using var file = await storage.OpenReadAsync("small/file.txt", Ct);

        Assert.Equal("tiny", await ReadAsync(file!.Content));
    }

    private static MemoryStream Text(string text) => new(Encoding.UTF8.GetBytes(text));

    private static async Task<string> ReadAsync(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return await reader.ReadToEndAsync(Ct);
    }
}
