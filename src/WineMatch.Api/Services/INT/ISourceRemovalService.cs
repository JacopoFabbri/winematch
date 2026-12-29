using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

/// <summary>Removes what came from an open source when its licence ends. It cannot be undone.</summary>
public interface ISourceRemovalService
{
    /// <summary>
    /// Stops the imports of <paramref name="source"/> ("OpenFoodFacts" or "Wikidata"), deletes its photos and the
    /// drinks nobody uses. Repeatable: at most a number of photos per call, then the result is not complete. Throws
    /// VALIDATION_FAILED (<c>source</c>, <c>confirmation</c>).
    /// </summary>
    Task<SourceRemovalResult> RemoveAsync(string source, string? confirmation, CancellationToken ct);
}
