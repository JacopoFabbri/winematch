namespace WineMatch.Api.Services.INT;

public interface IAgeVerificationService
{
    /// <summary>Throws AGE_VERIFICATION_UNAVAILABLE (503) without a provider or without the identity admin API.</summary>
    Task<Uri> StartAsync(string userId, Uri callback, CancellationToken ct);

    /// <summary>
    /// Checks the state and the outcome, then grants the user role. Returns false when the person is not an adult.
    /// Throws AGE_VERIFICATION_STATE_INVALID (400) and IDENTITY_UNAVAILABLE (503).
    /// </summary>
    Task<bool> CompleteAsync(string userId, string? state, IQueryCollection callbackQuery, CancellationToken ct);
}
