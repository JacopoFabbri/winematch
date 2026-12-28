namespace WineMatch.Infra.Images;

/// <summary>Not an accepted image: wrong format, corrupt data or too many pixels. The application maps it to its code.</summary>
public sealed class ImageInvalidException : Exception
{
    public ImageInvalidException()
    {
    }

    public ImageInvalidException(string message) : base(message)
    {
    }

    public ImageInvalidException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
