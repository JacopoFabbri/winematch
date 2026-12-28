using WineMatch.Api.Models.Seed;

namespace WineMatch.Api.SubServices.INT;

/// <summary>
/// Placeholder photos (illustrations, never people) and sample posts for Prova and Prova2. Idempotent: fixed ids, so
/// a second run adds only what is missing. Needs their profiles, cards and mutual follow (the Profiles seed).
/// </summary>
public interface ITestAccountSocialSeedSubService
{
    Task<SocialSeedResult> SeedAsync(string provaUserId, string prova2UserId, CancellationToken ct);
}
