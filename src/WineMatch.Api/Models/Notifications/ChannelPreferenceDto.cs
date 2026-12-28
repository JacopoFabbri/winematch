namespace WineMatch.Api.Models.Notifications;

public sealed record ChannelPreferenceDto(string Type, bool InApp, bool Push, bool Email);
