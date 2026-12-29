using WineMatch.Events.Models;

namespace WineMatch.Events.SubServices.INT;

/// <summary>Validates a create or update request.</summary>
public interface IEventDraftSubService
{
    /// <summary>
    /// Throws VALIDATION_FAILED with every field problem. A new start date may not be in the past (an unchanged one
    /// on update may); photos are checked only on create (<paramref name="existing"/> null).
    /// </summary>
    EventDraft Validate(SaveEventRequest request, SocialEvent? existing, DateTimeOffset now);
}
