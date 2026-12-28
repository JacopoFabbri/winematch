namespace WineMatch.ServiceDefaults.Errors;

public static class ProblemDetailsExtensionKeys
{
    public const string Code = "code";
    public const string TraceId = "traceId";

    /// <summary>List of <see cref="FieldProblem"/> for errors covering several fields.</summary>
    public const string Problems = "problems";
}
