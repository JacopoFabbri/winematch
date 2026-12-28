namespace WineMatch.Notifications.Models;

public sealed record PreferencesView(string Language, bool HasEmail, int PushSubscriptions, IReadOnlyList<TypePreference> Items);
