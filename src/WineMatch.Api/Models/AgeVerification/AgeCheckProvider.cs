namespace WineMatch.Api.Models.AgeVerification;

/// <summary>
/// The 18+ check. The real provider (double anonymity: the app learns only "adult yes/no") is still to be chosen
/// (PIANO, open point): until then production has <see cref="None"/> and new accounts wait without the user role.
/// </summary>
public enum AgeCheckProvider
{
    None,

    /// <summary>Answers "adult" without checking anything: accepted only in the Development environment.</summary>
    Development,
}
