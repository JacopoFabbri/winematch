using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>The label photos: the queue the gateway downloads, and the photo stored for a drink.</summary>
public interface ILabelImageSubService
{
    Task<LabelImageTaskList> ListPendingAsync(int limit, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c> (404).</summary>
    Task<LabelImageChange> SetAsync(Guid drinkId, SetLabelImageRequest request, CancellationToken ct);

    Task RecordFailureAsync(Guid drinkId, CancellationToken ct);

    Task<LabelImageFailures> CountFailedAsync(CancellationToken ct);

    /// <summary>Puts the given-up photos back in the download queue (e.g. after the network or a source was down).</summary>
    Task<LabelImageFailures> RequeueFailedAsync(CancellationToken ct);
}
