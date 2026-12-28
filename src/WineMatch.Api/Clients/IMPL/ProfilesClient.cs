using System.Globalization;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Profiles;
using WineMatch.ServiceDefaults.Clients;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Clients.IMPL;

public sealed class ProfilesClient : DownstreamClient, IProfilesClient
{
    private const string Base = "internal/profiles/";

    public ProfilesClient(HttpClient http) : base(http)
    {
    }

    public Task<ProfileDto> GetAsync(string userId, CancellationToken ct)
    {
        return GetAsync<ProfileDto>(Base + Uri.EscapeDataString(userId), ct);
    }

    public Task<ProfileDto> SaveAsync(string userId, SaveProfileDto request, CancellationToken ct)
    {
        return PutAsync<SaveProfileDto, ProfileDto>(Base + Uri.EscapeDataString(userId), request, ct);
    }

    public Task<TasteCardPageDto> ListCardAsync(string userId, DrinkCategory category, int? page, int? pageSize, CancellationToken ct)
    {
        var query = "?category=" + category;
        if (page is { } p)
        {
            query += "&page=" + p.ToString(CultureInfo.InvariantCulture);
        }

        if (pageSize is { } size)
        {
            query += "&pageSize=" + size.ToString(CultureInfo.InvariantCulture);
        }

        return GetAsync<TasteCardPageDto>(Card(userId) + query, ct);
    }

    public Task<TasteCardSummaryDto> SummaryAsync(string userId, CancellationToken ct)
    {
        return GetAsync<TasteCardSummaryDto>(Card(userId) + "/summary", ct);
    }

    public Task<TasteEntryDto> GetEntryAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        return GetAsync<TasteEntryDto>(Entry(userId, drinkId), ct);
    }

    public Task<TasteEntryDto> AddEntryAsync(string userId, AddTasteEntryDto request, CancellationToken ct)
    {
        return PostAsync<AddTasteEntryDto, TasteEntryDto>(Card(userId), request, ct);
    }

    public Task<TasteEntryDto> UpdateEntryAsync(string userId, Guid drinkId, TasteScoreDto request, CancellationToken ct)
    {
        return PutAsync<TasteScoreDto, TasteEntryDto>(Entry(userId, drinkId), request, ct);
    }

    public Task<TasteEntryDto> MoveEntryAsync(string userId, Guid drinkId, MoveTasteEntryDto request, CancellationToken ct)
    {
        return PostAsync<MoveTasteEntryDto, TasteEntryDto>(Entry(userId, drinkId) + "/move", request, ct);
    }

    public Task RemoveEntryAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        return DeleteAsync(Entry(userId, drinkId), ct);
    }

    public Task<TasteEntryDto> SaveVintageAsync(string userId, Guid drinkId, int year, TasteScoreDto request, CancellationToken ct)
    {
        return PutAsync<TasteScoreDto, TasteEntryDto>(Vintage(userId, drinkId, year), request, ct);
    }

    public Task RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct)
    {
        return DeleteAsync(Vintage(userId, drinkId, year), ct);
    }

    public Task<TestAccountsResultDto> SeedTestAccountsAsync(TestAccountsDto request, CancellationToken ct)
    {
        return PostAsync<TestAccountsDto, TestAccountsResultDto>(Base + "test-accounts", request, ct);
    }

    public Task<IReadOnlyList<ProfileCardDto>> GetCardsAsync(ProfileCardsDto request, CancellationToken ct)
    {
        return PostAsync<ProfileCardsDto, IReadOnlyList<ProfileCardDto>>(Base + "cards", request, ct);
    }

    private static string Card(string userId)
    {
        return Base + Uri.EscapeDataString(userId) + "/card";
    }

    private static string Entry(string userId, Guid drinkId)
    {
        return Card(userId) + "/" + drinkId.ToString("D");
    }

    private static string Vintage(string userId, Guid drinkId, int year)
    {
        return Entry(userId, drinkId) + "/vintages/" + year.ToString(CultureInfo.InvariantCulture);
    }
}
