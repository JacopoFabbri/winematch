namespace WineMatch.Api.Models.V1;

public sealed record NotificationChannelsV1Request(string Type, bool InApp, bool Push, bool Email);
