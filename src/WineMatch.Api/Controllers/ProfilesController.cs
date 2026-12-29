using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Controllers;

/// <summary>
/// Profiles and taste cards. Reading is open to every user with access (it is what the pool shows); writing is only
/// on the caller's own profile and card, under <c>me</c>.
/// </summary>
[ApiController]
[Route("api/v1/profiles")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class ProfilesController : V1ControllerBase
{
    private const string Me = "me";

    private readonly IProfileViewService _profiles;
    private readonly ITasteCardViewService _card;
    private readonly IProfilesClient _profilesClient;
    private readonly IV1Mapper _mapper;
    private readonly ISocialV1Mapper _social;

    public ProfilesController(IProfileViewService profiles, ITasteCardViewService card, IProfilesClient profilesClient, IV1Mapper mapper, ISocialV1Mapper social)
    {
        _profiles = profiles;
        _card = card;
        _profilesClient = profilesClient;
        _mapper = mapper;
        _social = social;
    }

    /// <summary>A few users by name, to invite them to an event: name and city, never someone in a block with the caller.</summary>
    [HttpGet("search")]
    [EnableRateLimiting(RateLimitPolicies.PeopleSearch)]
    public async Task<IReadOnlyList<ProfileMatchResult>> Search([FromQuery] string? q, CancellationToken ct)
    {
        var found = await _profilesClient.SearchAsync(CurrentUserId, q ?? string.Empty, ct);
        return found.Select(_social.ToMatch).ToList();
    }

    [HttpGet("{userId}")]
    public Task<ProfileResult> Get(string userId, CancellationToken ct)
    {
        return _profiles.GetAsync(Resolve(userId), CurrentUserId, ct);
    }

    [HttpPut(Me)]
    public Task<ProfileResult> Save(SaveProfileV1Request request, CancellationToken ct)
    {
        return _profiles.SaveAsync(CurrentUserId, request, ct);
    }

    [HttpGet("{userId}/card")]
    public Task<TasteCardPageResult> ListCard(string userId, [FromQuery] DrinkCategory category, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _card.ListAsync(Resolve(userId), category, page, pageSize, ct);
    }

    [HttpGet("{userId}/card/summary")]
    public async Task<TasteCardSummaryResult> Summary(string userId, CancellationToken ct)
    {
        return _mapper.ToSummary(await _profilesClient.SummaryAsync(Resolve(userId), ct));
    }

    [HttpGet("{userId}/card/{drinkId:guid}")]
    public Task<TasteEntryResult> GetEntry(string userId, Guid drinkId, CancellationToken ct)
    {
        return _card.GetAsync(Resolve(userId), drinkId, ct);
    }

    [HttpPost(Me + "/card")]
    public Task<TasteEntryResult> AddEntry(AddTasteEntryV1Request request, CancellationToken ct)
    {
        return _card.AddAsync(CurrentUserId, request, ct);
    }

    [HttpPut(Me + "/card/{drinkId:guid}")]
    public Task<TasteEntryResult> UpdateEntry(Guid drinkId, TasteScoreV1Request request, CancellationToken ct)
    {
        return _card.UpdateAsync(CurrentUserId, drinkId, request, ct);
    }

    [HttpPost(Me + "/card/{drinkId:guid}/move")]
    public Task<TasteEntryResult> MoveEntry(Guid drinkId, MoveTasteEntryV1Request request, CancellationToken ct)
    {
        return _card.MoveAsync(CurrentUserId, drinkId, request, ct);
    }

    [HttpDelete(Me + "/card/{drinkId:guid}")]
    public async Task<IActionResult> RemoveEntry(Guid drinkId, CancellationToken ct)
    {
        await _profilesClient.RemoveEntryAsync(CurrentUserId, drinkId, ct);
        return NoContent();
    }

    [HttpPut(Me + "/card/{drinkId:guid}/vintages/{year:int}")]
    public Task<TasteEntryResult> SaveVintage(Guid drinkId, int year, TasteScoreV1Request request, CancellationToken ct)
    {
        return _card.SaveVintageAsync(CurrentUserId, drinkId, year, request, ct);
    }

    [HttpDelete(Me + "/card/{drinkId:guid}/vintages/{year:int}")]
    public async Task<IActionResult> RemoveVintage(Guid drinkId, int year, CancellationToken ct)
    {
        await _profilesClient.RemoveVintageAsync(CurrentUserId, drinkId, year, ct);
        return NoContent();
    }

    /// <summary>"me" reads the caller's own profile or card with the same routes used for the others.</summary>
    private string Resolve(string userId)
    {
        return string.Equals(userId, Me, StringComparison.Ordinal) ? CurrentUserId : userId;
    }
}
