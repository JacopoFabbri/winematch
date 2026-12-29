namespace WineMatch.Events.Models;

public sealed record CreatedComment(EventComment Comment, bool IsNew);
