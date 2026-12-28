namespace WineMatch.Infra.Storage;

/// <summary>A stored file opened for reading. Disposing it closes the content stream.</summary>
public sealed record StoredFile(Stream Content, string ContentType, long Length) : IAsyncDisposable, IDisposable
{
    public ValueTask DisposeAsync()
    {
        return Content.DisposeAsync();
    }

    public void Dispose()
    {
        Content.Dispose();
    }
}
