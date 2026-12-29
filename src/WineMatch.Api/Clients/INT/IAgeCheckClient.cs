namespace WineMatch.Api.Clients.INT;

/// <summary>
/// The provider of the 18+ check. It receives an opaque state and the callback address, and on the callback tells only
/// whether the person is an adult. Throws AGE_VERIFICATION_UNAVAILABLE (503) when there is no provider.
/// </summary>
public interface IAgeCheckClient
{
    /// <summary>The address where the browser goes to make the check.</summary>
    Task<Uri> StartAsync(string state, Uri callback, CancellationToken ct);

    /// <summary>Reads the outcome from the callback query (a real provider checks it server to server).</summary>
    Task<bool> IsAdultAsync(IQueryCollection callbackQuery, CancellationToken ct);
}
