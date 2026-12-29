using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.IMPL;

public sealed class EventsV1Mapper : IEventsV1Mapper
{
    public EventResult ToEvent(EventDto item, IReadOnlyDictionary<string, string> names, string viewerId)
    {
        var photos = new List<EventPhotoResult>(item.Photos.Count);
        foreach (var photo in item.Photos)
        {
            photos.Add(new EventPhotoResult(photo.PhotoId, photo.Width, photo.Height, $"/api/v1/events/{item.Id:D}/photos/{photo.PhotoId:D}"));
        }

        var place = item.Place is { } p ? new PostPlaceResult(p.Id, p.Name, p.City, p.CountryCode, p.Latitude, p.Longitude) : null;
        var options = new EventOptionsV1(item.Options.Answers, item.Options.GuestListVisible, item.Options.GuestsCanInvite, item.Options.GroupChat);
        var counts = new EventCountsResult(item.Counts.Going, item.Counts.Maybe, item.Counts.NotGoing, item.Counts.Invited, item.Counts.Comments);
        return new EventResult(
            item.Id,
            User(item.OrganizerId, names),
            item.Title,
            item.Description,
            item.StartsAt,
            item.EndsAt,
            item.Visibility,
            new EventCityV1(item.City.OsmId, item.City.Name, item.City.CountryCode),
            place,
            options,
            item.SourceUrl,
            photos,
            counts,
            item.ViewerAnswer,
            item.ViewerInvitedBy is { } inviter ? User(inviter, names) : null,
            string.Equals(item.OrganizerId, viewerId, StringComparison.Ordinal),
            item.ViewerCanInvite,
            item.ViewerCanSeeGuests,
            item.CreatedAt);
    }

    public SaveEventDto ToSave(Guid eventId, SaveEventV1Request request, IReadOnlyList<EventPhotoRefDto>? photos)
    {
        var city = request.City is { } c ? new EventCityDto(c.OsmId, c.Name, c.CountryCode) : null;
        var place = request.Place is { } p ? new EventPlaceDto(p.Id, p.Name, p.City, p.CountryCode, p.Latitude, p.Longitude) : null;
        var options = request.Options is { } o ? new EventOptionsDto(o.Answers, o.GuestListVisible, o.GuestsCanInvite, o.GroupChat) : null;
        return new SaveEventDto(eventId, request.Title, request.Description, request.StartsAt, request.EndsAt, request.Visibility, city, place, options, request.SourceUrl, photos);
    }

    public GuestResult ToGuest(GuestDto guest, IReadOnlyDictionary<string, string> names)
    {
        return new GuestResult(User(guest.UserId, names), guest.Answer, guest.InvitedBy is { } inviter ? User(inviter, names) : null);
    }

    public CommentResult ToComment(EventCommentDto comment, IReadOnlyDictionary<string, string> names, string viewerId, string organizerId)
    {
        var canDelete = string.Equals(comment.AuthorId, viewerId, StringComparison.Ordinal) || string.Equals(organizerId, viewerId, StringComparison.Ordinal);
        return new CommentResult(comment.Id, User(comment.AuthorId, names), comment.Text, comment.CreatedAt, canDelete);
    }

    /// <summary>Only names: events never show personal photos (the viewer may not follow the organizer).</summary>
    private static PostUserResult User(string userId, IReadOnlyDictionary<string, string> names)
    {
        return new PostUserResult(userId, names.GetValueOrDefault(userId), null);
    }
}
