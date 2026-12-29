namespace WineMatch.Api.SubServices.INT;

/// <summary>
/// The state sent to the provider: the user id, signed and encrypted with an expiry, so the callback cannot be replayed
/// later or used for another account.
/// </summary>
public interface IAgeVerificationStateSubService
{
    string Create(string userId);

    /// <summary>Throws AGE_VERIFICATION_STATE_INVALID (400) when the state is forged, expired or of another user.</summary>
    void EnsureValid(string? state, string userId);
}
