namespace WineMatch.Notifications.Models;

public sealed record EmailMessage(string To, string Subject, string Body);
