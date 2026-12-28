using Microsoft.AspNetCore.Http;

namespace WineMatch.ServiceDefaults.Errors;

/// <summary>
/// Expected application error. The global handler turns it into a ProblemDetails carrying
/// <see cref="Code"/>; <see cref="Exception.Message"/> is technical and only meant for logs.
/// </summary>
public class WineMatchException
    : Exception
{
    public string Code { get; }
    public int StatusCode { get; }
    public IReadOnlyDictionary<string, object?> Extensions { get; }

    public WineMatchException(
    string code,
    string message,
    int statusCode = StatusCodes.Status400BadRequest,
    IReadOnlyDictionary<string, object?>? extensions = null,
    Exception? innerException = null) : base(message, innerException)
    {
        Code = code;
        StatusCode = statusCode;
        Extensions = extensions ?? new Dictionary<string, object?>();
    }
}
