using System.Text.Json;

namespace WineMatch.Api.Models.Account;

/// <summary>One file of the user's data download: what one service keeps, as the service wrote it.</summary>
public sealed record AccountExportPart(string Name, JsonElement Data);
