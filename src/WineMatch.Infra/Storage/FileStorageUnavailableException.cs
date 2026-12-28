namespace WineMatch.Infra.Storage;

/// <summary>The storage could not be reached or refused the operation (disk, network, credentials, bucket).</summary>
public sealed class FileStorageUnavailableException : Exception
{
    public FileStorageUnavailableException()
    {
    }

    public FileStorageUnavailableException(string message)
        : base(message)
    {
    }

    public FileStorageUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
