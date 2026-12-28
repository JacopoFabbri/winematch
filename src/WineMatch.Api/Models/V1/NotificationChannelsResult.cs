namespace WineMatch.Api.Models.V1;

public sealed record NotificationChannelsResult(string Type, bool InApp, bool Push, bool Email);
