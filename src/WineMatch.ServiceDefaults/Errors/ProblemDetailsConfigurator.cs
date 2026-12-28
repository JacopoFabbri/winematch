using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace WineMatch.ServiceDefaults.Errors;

/// <summary>
/// Adds <c>code</c> and <c>traceId</c> to every ProblemDetails, including those produced by the
/// framework (status code pages, authentication challenges), so the frontend can always rely on a code.
/// </summary>
internal sealed class ProblemDetailsConfigurator : IConfigureOptions<ProblemDetailsOptions>
{
    public void Configure(ProblemDetailsOptions options)
    {
        options.CustomizeProblemDetails = Enrich;
    }

    internal static void Enrich(ProblemDetailsContext context)
    {
        var extensions = context.ProblemDetails.Extensions;
        extensions.TryAdd(ProblemDetailsExtensionKeys.Code, CodeForStatus(context.ProblemDetails.Status));
        extensions.TryAdd(ProblemDetailsExtensionKeys.TraceId, Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);
    }

    internal static string CodeForStatus(int? status)
    {
        return status switch
        {
            StatusCodes.Status400BadRequest => ErrorCodes.ValidationFailed,
            StatusCodes.Status401Unauthorized => ErrorCodes.Unauthenticated,
            StatusCodes.Status403Forbidden => ErrorCodes.Forbidden,
            StatusCodes.Status404NotFound => ErrorCodes.NotFound,
            StatusCodes.Status409Conflict => ErrorCodes.Conflict,
            StatusCodes.Status429TooManyRequests => ErrorCodes.RateLimited,
            StatusCodes.Status503ServiceUnavailable => ErrorCodes.ServiceUnavailable,
            _ => ErrorCodes.InternalError,
        };
    }
}
