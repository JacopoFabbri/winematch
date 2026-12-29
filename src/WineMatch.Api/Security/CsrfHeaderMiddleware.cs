using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Security;

/// <summary>
/// Every unsafe request must carry <c>X-CSRF: 1</c>: the session is a cookie, which the browser also sends on requests
/// started by other sites. A foreign site cannot add a custom header without a CORS preflight, which the gateway never
/// allows. The OIDC callback never reaches this middleware: the authentication middleware handles it before.
/// </summary>
internal sealed class CsrfHeaderMiddleware
{
    public const string HeaderName = "X-CSRF";
    public const string HeaderValue = "1";

    /// <summary>
    /// The browser posts CSP violation reports on its own and cannot add the header. Exempt because the endpoint
    /// changes nothing (it only writes a log line), so there is nothing a foreign site could make the user do.
    /// </summary>
    internal const string CspReportsPath = "/api/v1/csp-reports";

    private readonly RequestDelegate _next;

    public CsrfHeaderMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        if (RequiresHeader(context.Request) && !HasHeader(context.Request))
        {
            throw new WineMatchException(
                ErrorCodes.CsrfHeaderMissing,
                $"Unsafe request without the {HeaderName} header.",
                StatusCodes.Status403Forbidden);
        }

        return _next(context);
    }

    internal static bool RequiresHeader(HttpRequest request)
    {
        return !IsSafeMethod(request.Method) && !request.Path.Equals(CspReportsPath, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSafeMethod(string method)
    {
        return HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method);
    }

    private static bool HasHeader(HttpRequest request)
    {
        return request.Headers.TryGetValue(HeaderName, out var value) && value == HeaderValue;
    }
}
