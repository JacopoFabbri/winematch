using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Controllers;

/// <summary>
/// The catalog: search of the listed drinks (approved, or imported and complete), proposals of new ones and their
/// label photos.
/// </summary>
[ApiController]
[Route("api/v1/drinks")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class DrinksController : V1ControllerBase
{
    private const long UploadRequestLimit = PhotoLimits.MaxBytes + (64 * 1024);
    private const string ImmutableCache = "private, max-age=31536000, immutable";

    private readonly ICatalogClient _catalog;
    private readonly ILabelImageService _labels;
    private readonly IV1Mapper _mapper;

    public DrinksController(ICatalogClient catalog, ILabelImageService labels, IV1Mapper mapper)
    {
        _catalog = catalog;
        _labels = labels;
        _mapper = mapper;
    }

    [HttpGet]
    public async Task<DrinkPageResult> Search([FromQuery] string? q, [FromQuery] DrinkCategory? category, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _mapper.ToDrinkPage(await _catalog.SearchAsync(q, category, page, pageSize, ct));
    }

    /// <summary>Listed drinks; the proposer and the admins also see the others.</summary>
    [HttpGet("{id:guid}")]
    public async Task<DrinkResult> Get(Guid id, CancellationToken ct)
    {
        var drink = await _catalog.GetAsync(id, ct);
        if (!drink.IsVisibleTo(CurrentUserId, IsAdmin))
        {
            throw new WineMatchException(ErrorCodes.DrinkNotFound, $"Drink {id} is not listed.", StatusCodes.Status404NotFound);
        }

        return _mapper.ToDrink(drink);
    }

    /// <summary>
    /// The label photo, as the request body (JPEG, PNG or WebP): the proposer while the drink is in review, or an
    /// admin. It replaces the previous one, also one copied from an open source.
    /// </summary>
    [HttpPost("{id:guid}/label")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [RequestSizeLimit(UploadRequestLimit)]
    public Task<DrinkResult> UploadLabel(Guid id, CancellationToken ct)
    {
        return _labels.UploadAsync(CurrentUserId, IsAdmin, id, Request.Body, Request.ContentLength, ct);
    }

    [HttpGet("{id:guid}/labels/{imageId:guid}/{variant}")]
    public async Task<IActionResult> GetLabel(Guid id, Guid imageId, string variant, CancellationToken ct)
    {
        var file = await _labels.OpenAsync(CurrentUserId, IsAdmin, id, imageId, variant, ct);
        Response.Headers.CacheControl = ImmutableCache;
        return File(file.Content, file.ContentType);
    }

    /// <summary>
    /// The drinks of the catalog a label is about, from the text the browser read on the photo: the photo itself
    /// never leaves the device. Recognition on the server (a vision provider) is an open point of phase 7.
    /// </summary>
    [HttpPost("label-matches")]
    public async Task<LabelMatchesResult> MatchLabel(LabelMatchV1Request request, CancellationToken ct)
    {
        return _mapper.ToLabelMatches(await _catalog.MatchLabelAsync(_mapper.ToLabelMatchRequest(request), ct));
    }

    [HttpPost("proposals")]
    public async Task<DrinkResult> Propose(ProposeDrinkV1Request request, CancellationToken ct)
    {
        var proposal = _mapper.ToProposal(Guid.NewGuid(), CurrentUserId, request);
        return _mapper.ToDrink(await _catalog.ProposeAsync(proposal, ct));
    }

    [HttpGet("proposals/mine")]
    public async Task<DrinkPageResult> ListMine([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _mapper.ToDrinkPage(await _catalog.ListProposedByAsync(CurrentUserId, page, pageSize, ct));
    }
}
