using WineMatch.ServiceDefaults.Models;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Services.INT;
using WineMatch.Catalog.SubServices.IMPL;

namespace WineMatch.Catalog.Controllers;

/// <summary>
/// Called by the gateway only: it has already checked the user and, for the review endpoints, the admin role.
/// </summary>
[ApiController]
[Route("internal/drinks")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalDrinksController : ControllerBase
{
    private readonly IDrinkService _drinks;

    public InternalDrinksController(IDrinkService drinks)
    {
        _drinks = drinks;
    }

    [HttpGet]
    public Task<DrinkPage> Search([FromQuery] string? q, [FromQuery] DrinkCategory? category, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _drinks.SearchAsync(q, category, page, pageSize, ct);
    }

    /// <summary>The drinks a label is about, from the text read on it (OCR in the browser or a provider).</summary>
    [HttpPost("label-matches")]
    public Task<LabelMatchResult> MatchLabel(LabelMatchRequest request, CancellationToken ct)
    {
        return _drinks.MatchLabelAsync(request, ct);
    }

    [HttpGet("{id:guid}")]
    public Task<DrinkView> Get(Guid id, CancellationToken ct)
    {
        return _drinks.GetAsync(id, ct);
    }

    [HttpPost("batch")]
    public Task<IReadOnlyList<DrinkView>> GetMany(DrinkBatchRequest request, CancellationToken ct)
    {
        return _drinks.GetManyAsync(request, ct);
    }

    [HttpPost("proposals")]
    public Task<DrinkView> Propose(ProposeDrinkRequest request, CancellationToken ct)
    {
        return _drinks.ProposeAsync(request, ct);
    }

    [HttpGet("proposals")]
    public Task<DrinkPage> ListProposedBy([FromQuery] string userId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _drinks.ListProposedByAsync(userId, page, pageSize, ct);
    }

    [HttpGet("pending")]
    public Task<DrinkPage> ListPending([FromQuery] ReviewOrigin? origin, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _drinks.ListPendingAsync(origin, page, pageSize, ct);
    }

    /// <summary>The label photos the gateway downloads and stores (it owns the files).</summary>
    [HttpGet("label-images/pending")]
    public Task<LabelImageTaskList> ListPendingLabelImages([FromQuery] int? limit, CancellationToken ct)
    {
        return _drinks.ListPendingLabelImagesAsync(limit ?? LabelImageSubService.MaxBatch, ct);
    }

    [HttpGet("label-images/failed")]
    public Task<LabelImageFailures> CountFailedLabelImages(CancellationToken ct)
    {
        return _drinks.CountFailedLabelImagesAsync(ct);
    }

    [HttpPost("label-images/failed/requeue")]
    public Task<LabelImageFailures> RequeueFailedLabelImages(CancellationToken ct)
    {
        return _drinks.RequeueFailedLabelImagesAsync(ct);
    }

    [HttpPut("{id:guid}/label-image")]
    public Task<LabelImageChange> SetLabelImage(Guid id, SetLabelImageRequest request, CancellationToken ct)
    {
        return _drinks.SetLabelImageAsync(id, request, ct);
    }

    [HttpPost("{id:guid}/label-image/failures")]
    public async Task<IActionResult> RecordLabelImageFailure(Guid id, CancellationToken ct)
    {
        await _drinks.RecordLabelImageFailureAsync(id, ct);
        return NoContent();
    }

    /// <summary>An admin corrects a pending drink before approving it.</summary>
    [HttpPut("{id:guid}")]
    public Task<DrinkView> Correct(Guid id, CorrectDrinkRequest request, CancellationToken ct)
    {
        return _drinks.CorrectAsync(id, request, ct);
    }

    [HttpPost("{id:guid}/review")]
    public Task<DrinkView> Review(Guid id, ReviewDrinkRequest request, CancellationToken ct)
    {
        return _drinks.ReviewAsync(id, request, ct);
    }

    [HttpDelete("users/{userId}/data")]
    public Task<UserDataDeletion> DeleteUserData(string userId, CancellationToken ct)
    {
        return _drinks.DeleteUserDataAsync(userId, ct);
    }
}
