using WineMatch.Api.Models.Seed;

namespace WineMatch.Api.SubServices.INT;

/// <summary>
/// Sample events of Prova and Prova2 (one public, one private, each inviting the other to "Invitations received"),
/// with a placeholder photo. Idempotent on fixed ids; a sample event already
/// over is moved ahead, with its other fields and answers as they are. Needs the profiles (the Profiles seed) for the city.
/// </summary>
public interface ITestAccountEventSeedSubService
{
    Task<EventSeedResult> SeedAsync(string provaUserId, string prova2UserId, CancellationToken ct);
}
