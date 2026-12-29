using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.V1;

/// <summary>The text read on a label (OCR in the browser), optionally one category to search in.</summary>
public sealed record LabelMatchV1Request(string? Text, DrinkCategory? Category);
