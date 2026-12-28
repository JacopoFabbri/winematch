using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

public interface IProfileDraftSubService
{
    /// <summary>Throws <c>VALIDATION_FAILED</c> (400) with the <c>problems</c> of every invalid field.</summary>
    ProfileDraft Validate(SaveProfileRequest request, DateOnly today);
}
