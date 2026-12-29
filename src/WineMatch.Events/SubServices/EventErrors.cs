using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Events.SubServices;

/// <summary>The errors that more than one sub-service raises.</summary>
public static class EventErrors
{
    public static WineMatchException NotFound(Guid eventId)
    {
        return new WineMatchException(ErrorCodes.EventNotFound, $"No visible event {eventId}.", StatusCodes.Status404NotFound);
    }
}
