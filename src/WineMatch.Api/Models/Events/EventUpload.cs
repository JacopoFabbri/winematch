using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Models.Events;

/// <summary>The parts of a new event: the fields (JSON) and the photos (1 to 6).</summary>
public sealed record EventUpload(SaveEventV1Request Event, IReadOnlyList<byte[]> Photos);
