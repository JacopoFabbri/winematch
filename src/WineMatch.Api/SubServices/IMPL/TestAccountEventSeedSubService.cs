using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Seed;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Images.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class TestAccountEventSeedSubService : ITestAccountEventSeedSubService
{
    private const int PhotoWidth = 1200;
    private const int PhotoHeight = 900;
    private const int StartHour = 19;
    private const string Public = "Public";
    private const string Private = "Private";
    private const string Forward = "Forward";

    private readonly IProfilesClient _profiles;
    private readonly IEventsClient _events;
    private readonly IPhotoSubService _photos;
    private readonly IPlaceholderImageGenerator _placeholders;
    private readonly TimeProvider _time;

    public TestAccountEventSeedSubService(IProfilesClient profiles, IEventsClient events, IPhotoSubService photos, IPlaceholderImageGenerator placeholders, TimeProvider time)
    {
        _profiles = profiles;
        _events = events;
        _photos = photos;
        _placeholders = placeholders;
        _time = time;
    }

    public async Task<EventSeedResult> SeedAsync(string provaUserId, string prova2UserId, CancellationToken ct)
    {
        var prova = await SeedAsync(provaUserId, prova2UserId, SeedEvent.Prova, ct);
        var prova2 = await SeedAsync(prova2UserId, provaUserId, SeedEvent.Prova2, ct);
        return new EventSeedResult(prova.Events + prova2.Events, prova.Moved + prova2.Moved);
    }

    private async Task<EventSeedResult> SeedAsync(string userId, string otherUserId, IReadOnlyList<SeedEvent> events, CancellationToken ct)
    {
        var profile = await _profiles.GetAsync(userId, ct);
        var city = new EventCityDto(profile.City.OsmId, profile.City.Name, profile.City.CountryCode);
        var added = 0;
        var moved = 0;
        foreach (var item in events)
        {
            var existing = await FindAsync(item.Id, userId, ct);
            if (existing is null)
            {
                await CreateAsync(userId, item, city, ct);
                added++;
            }
            else if ((existing.EndsAt ?? existing.StartsAt) < _time.GetUtcNow())
            {
                await MoveAheadAsync(userId, item, existing, ct);
                moved++;
            }

            // Also when the event was there already: an invitation lost to an earlier failure is added now.
            if (item.InvitesTheOther)
            {
                await _events.InviteAsync(item.Id, userId, new InviteDto(otherUserId, Forward), ct);
            }
        }

        return new EventSeedResult(added, moved);
    }

    private async Task CreateAsync(string userId, SeedEvent item, EventCityDto city, CancellationToken ct)
    {
        var stored = await _photos.StoreEventPhotoAsync(item.Id, item.PhotoId, _placeholders.CreatePng(PhotoWidth, PhotoHeight, item.Hue), ct);
        var startsAt = NextStart(item);
        var options = new EventOptionsDto(item.Answers, item.GuestListVisible, item.GuestsCanInvite, false);
        var request = new SaveEventDto(
            item.Id,
            item.Title,
            item.Description,
            startsAt,
            startsAt.AddHours(item.Hours),
            item.IsPublic ? Public : Private,
            city,
            null,
            options,
            null,
            [new EventPhotoRefDto(item.PhotoId, stored.Width, stored.Height)]);
        await _events.CreateAsync(userId, request, ct);
    }

    /// <summary>Only the dates change: what the account edited since the first seed stays.</summary>
    private async Task MoveAheadAsync(string userId, SeedEvent item, EventDto existing, CancellationToken ct)
    {
        var startsAt = NextStart(item);
        var endsAt = startsAt + (existing.EndsAt - existing.StartsAt);
        var request = new SaveEventDto(existing.Id, existing.Title, existing.Description, startsAt, endsAt, existing.Visibility, existing.City, existing.Place, existing.Options, existing.SourceUrl, null);
        await _events.UpdateAsync(userId, existing.Id, request, ct);
    }

    private DateTimeOffset NextStart(SeedEvent item)
    {
        return new DateTimeOffset(_time.GetUtcNow().UtcDateTime.Date.AddDays(item.DaysAhead).AddHours(StartHour), TimeSpan.Zero);
    }

    private async Task<EventDto?> FindAsync(Guid eventId, string userId, CancellationToken ct)
    {
        try
        {
            return await _events.GetAsync(eventId, userId, ct);
        }
        catch (WineMatchException ex) when (ex.Code == ErrorCodes.EventNotFound)
        {
            return null;
        }
    }
}
