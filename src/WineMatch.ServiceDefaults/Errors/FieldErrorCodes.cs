namespace WineMatch.ServiceDefaults.Errors;

/// <summary>
/// Stable per-field codes, listed in the <c>problems</c> extension (<see cref="FieldProblem"/>) of an error
/// that covers several fields at once. Shared with the frontend (see ERRORI_UI.md).
/// </summary>
public static class FieldErrorCodes
{
    public const string Required = "REQUIRED";
    public const string TooShort = "TOO_SHORT";
    public const string TooLong = "TOO_LONG";
    public const string InvalidFormat = "INVALID_FORMAT";
    public const string OutOfRange = "OUT_OF_RANGE";
    public const string Duplicate = "DUPLICATE";

    /// <summary>A tagged user is not a mutual follower of the author.</summary>
    public const string NotMutual = "NOT_MUTUAL";
}
