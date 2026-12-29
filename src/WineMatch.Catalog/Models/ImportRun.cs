namespace WineMatch.Catalog.Models;

/// <summary>The last import of a source: the scheduler runs it again only after the configured interval.</summary>
public sealed record ImportRun
{
    public const int ErrorCodeMaxLength = 64;

    public required DrinkSource Source { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? FinishedAt { get; init; }

    public int Seen { get; init; }

    public int Inserted { get; init; }

    /// <summary>Null when the run went to the end.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>Set when the licence of the source ended: it is never imported again.</summary>
    public DateTimeOffset? StoppedAt { get; init; }

    public static ImportRun Started(DrinkSource source, DateTimeOffset now)
    {
        return new() { Source = source, StartedAt = now };
    }

    public ImportRun Finished(ImportResult result, DateTimeOffset now)
    {
        return this with { FinishedAt = now, Seen = result.Seen, Inserted = result.Inserted, ErrorCode = null };
    }

    public ImportRun Failed(string errorCode, DateTimeOffset now)
    {
        return this with { FinishedAt = now, ErrorCode = errorCode };
    }
}
