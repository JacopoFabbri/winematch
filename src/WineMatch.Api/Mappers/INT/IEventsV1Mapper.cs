using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.INT;

/// <summary>Events, invitations, guests and event comments between the internal DTOs and the v1 results.</summary>
public interface IEventsV1Mapper
{
    EventResult ToEvent(EventDto item, IReadOnlyDictionary<string, string> names, string viewerId);

    SaveEventDto ToSave(Guid eventId, SaveEventV1Request request, IReadOnlyList<EventPhotoRefDto>? photos);

    GuestResult ToGuest(GuestDto guest, IReadOnlyDictionary<string, string> names);

    CommentResult ToComment(EventCommentDto comment, IReadOnlyDictionary<string, string> names, string viewerId, string organizerId);
}
