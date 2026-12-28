namespace WineMatch.ServiceDefaults.Errors;

/// <summary>One invalid field: <paramref name="Key"/> is the camelCase field name, <paramref name="Code"/> a <see cref="FieldErrorCodes"/> value.</summary>
public sealed record FieldProblem(string Key, string Code)
{
    public static FieldProblem Create(string key, string code)
    {
        return new(key, code);
    }
}
