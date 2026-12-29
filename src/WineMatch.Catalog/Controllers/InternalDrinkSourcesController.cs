using Microsoft.AspNetCore.Mvc;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Services.INT;
using WineMatch.Catalog.SubServices.IMPL;

namespace WineMatch.Catalog.Controllers;

/// <summary>
/// Removal of an open source when its licence ends, called by the gateway only: it has already checked the admin role
/// and the confirmation phrase.
/// </summary>
[ApiController]
[Route("internal/drink-sources/{source}")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalDrinkSourcesController : ControllerBase
{
    private readonly IDrinkSourceService _sources;

    public InternalDrinkSourcesController(IDrinkSourceService sources)
    {
        _sources = sources;
    }

    [HttpPost("stop")]
    public async Task<IActionResult> Stop(DrinkSource source, CancellationToken ct)
    {
        await _sources.StopAsync(source, ct);
        return NoContent();
    }

    [HttpGet("images")]
    public Task<SourceImageList> ListImages(DrinkSource source, [FromQuery] int? limit, CancellationToken ct)
    {
        return _sources.ListImagesAsync(source, limit ?? DrinkSourceSubService.MaxImages, ct);
    }

    [HttpPost("images/cleared")]
    public async Task<IActionResult> ClearImages(DrinkSource source, ClearSourceImagesRequest request, CancellationToken ct)
    {
        await _sources.ClearImagesAsync(source, request, ct);
        return NoContent();
    }

    /// <summary>Deletes the drinks no card and no post uses, once their photo is cleared.</summary>
    [HttpDelete("drinks")]
    public Task<SourceRemoval> DeleteUnused(DrinkSource source, CancellationToken ct)
    {
        return _sources.DeleteUnusedAsync(source, ct);
    }
}
