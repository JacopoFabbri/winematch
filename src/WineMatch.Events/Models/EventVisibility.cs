namespace WineMatch.Events.Models;

/// <summary>A public event is seen by everyone; a private one only by its organizer and the people invited.</summary>
public enum EventVisibility
{
    Public,
    Private,
}
