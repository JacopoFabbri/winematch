namespace WineMatch.ServiceDefaults.Errors;

public static class ProblemDetailsExtensionKeys
{
    public const string Code = "code";
    public const string TraceId = "traceId";

    /// <summary>Seconds to wait after a 429, when the limiter knows them (same value as <c>Retry-After</c>).</summary>
    public const string RetryAfterSeconds = "retryAfterSeconds";

    /// <summary>List of <see cref="FieldProblem"/> for errors covering several fields.</summary>
    public const string Problems = "problems";
}
