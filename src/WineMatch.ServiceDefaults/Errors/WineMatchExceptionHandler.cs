using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WineMatch.ServiceDefaults.Errors;

/// <summary>
/// Converts exceptions into ProblemDetails. Unexpected errors expose their message only in Development.
/// </summary>
internal sealed partial class WineMatchExceptionHandler : IExceptionHandler
{
    private const string UnexpectedErrorDetail = "An unexpected error occurred.";

    private readonly IProblemDetailsService _problemDetails;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<WineMatchExceptionHandler> _logger;

    public WineMatchExceptionHandler(
        IProblemDetailsService problemDetails,
        IHostEnvironment environment,
        ILogger<WineMatchExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _environment = environment;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception is WineMatchException known
            ? FromKnown(known)
            : FromUnexpected(exception);

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private ProblemDetails FromKnown(WineMatchException exception)
    {
        LogKnownError(_logger, exception.Code, exception.StatusCode, exception.Message);

        var problem = new ProblemDetails { Status = exception.StatusCode, Detail = exception.Message };
        problem.Extensions[ProblemDetailsExtensionKeys.Code] = exception.Code;
        foreach (var (key, value) in exception.Extensions)
        {
            problem.Extensions[key] = value;
        }

        return problem;
    }

    private ProblemDetails FromUnexpected(Exception exception)
    {
        LogUnexpectedError(_logger, exception);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Detail = _environment.IsDevelopment() ? exception.Message : UnexpectedErrorDetail,
        };
        problem.Extensions[ProblemDetailsExtensionKeys.Code] = ErrorCodes.InternalError;
        return problem;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request failed with {Code} ({StatusCode}): {Reason}")]
    private static partial void LogKnownError(ILogger logger, string code, int statusCode, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception")]
    private static partial void LogUnexpectedError(ILogger logger, Exception exception);
}
