using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>Review queue of the drinks proposed by users.</summary>
[ApiController]
[Route("api/v1/admin/drinks")]
[Authorize(Policy = WineMatchPolicies.Admin)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class AdminDrinksController : V1ControllerBase
{
    private readonly ICatalogClient _catalog;
    private readonly IV1Mapper _mapper;

    public AdminDrinksController(ICatalogClient catalog, IV1Mapper mapper)
    {
        _catalog = catalog;
        _mapper = mapper;
    }

    [HttpGet("pending")]
    public async Task<DrinkPageResult> ListPending([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _mapper.ToDrinkPage(await _catalog.ListPendingAsync(page, pageSize, ct));
    }

    [HttpPost("{id:guid}/review")]
    public async Task<DrinkResult> Review(Guid id, ReviewDrinkV1Request request, CancellationToken ct)
    {
        return _mapper.ToDrink(await _catalog.ReviewAsync(id, new CatalogReviewRequest(request.Decision), ct));
    }
}
