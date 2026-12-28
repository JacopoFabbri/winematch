using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

/// <summary>A profile with the counts of its card, as the viewer may see it.</summary>
public interface IProfileViewService
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c>.</summary>
    Task<ProfileResult> GetAsync(string userId, string viewerId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>.</summary>
    Task<ProfileResult> SaveAsync(string userId, SaveProfileV1Request request, CancellationToken ct);
}
