namespace WineMatch.Chat.Models;

/// <summary>The chat after a sync, and what to tell its people; <c>Change</c> null when it was already right.</summary>
public sealed record EventChatSync(EventChatView View, MembersChange? Change);
