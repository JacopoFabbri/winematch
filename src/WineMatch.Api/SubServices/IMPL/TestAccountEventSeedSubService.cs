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
        var added = await SeedAsync(provaUserId, prova2UserId, SeedEvent.Prova, ct) + await SeedAsync(prova2UserId, provaUserId, SeedEvent.Prova2, ct);
        return new EventSeedResult(added);
    }

    private async Task<int> SeedAsync(string userId, string otherUserId, IReadOnlyList<SeedEvent> events, CancellationToken ct)
    {
        var profile = await _profiles.GetAsync(userId, ct);
        var city = new EventCityDto(profile.City.OsmId, profile.City.Name, profile.City.CountryCode);
        var added = 0;
        foreach (var item in events)
        {
            if (!await ExistsAsync(item.Id, userId, ct))
            {
                await CreateAsync(userId, item, city, ct);
                added++;
            }

            // Also when the event was there already: an invitation lost to an earlier failure is added now.
            if (item.InvitesTheOther)
            {
                await _events.InviteAsync(item.Id, userId, new InviteDto(otherUserId, Forward), ct);
            }
        }

        return added;
    }

    private async Task CreateAsync(string userId, SeedEvent item, EventCityDto city, CancellationToken ct)
    {
        var stored = await _photos.StoreEventPhotoAsync(item.Id, item.PhotoId, _placeholders.CreatePng(PhotoWidth, PhotoHeight, item.Hue), ct);
        var day = _time.GetUtcNow().UtcDateTime.Date.AddDays(item.DaysAhead).AddHours(StartHour);
        var startsAt = new DateTimeOffset(day, TimeSpan.Zero);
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

    private async Task<bool> ExistsAsync(Guid eventId, string userId, CancellationToken ct)
    {
        try
        {
            await _events.GetAsync(eventId, userId, ct);
            return true;
        }
        catch (WineMatchException ex) when (ex.Code == ErrorCodes.EventNotFound)
        {
            return false;
        }
    }
}
