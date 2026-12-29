using System.Text.Json;
using System.Globalization;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Profiles;
using WineMatch.ServiceDefaults.Clients;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Clients.IMPL;

public sealed class ProfilesClient : DownstreamClient, IProfilesClient
{
    private const string Reports = "internal/reports";

    private const string Base = "internal/profiles/";

    public ProfilesClient(HttpClient http) : base(http)
    {
    }

    public Task<ProfileDto> GetAsync(string userId, CancellationToken ct)
    {
        return GetAsync<ProfileDto>(Base + Uri.EscapeDataString(userId), ct);
    }

    public async Task<IReadOnlyList<ProfileMatchDto>> SearchAsync(string viewerId, string text, CancellationToken ct)
    {
        return await GetAsync<List<ProfileMatchDto>>(Base + "users/" + Uri.EscapeDataString(viewerId) + "/search?q=" + Uri.EscapeDataString(text), ct);
    }

    public Task<ProfileDto> SaveAsync(string userId, SaveProfileDto request, CancellationToken ct)
    {
        return PutAsync<SaveProfileDto, ProfileDto>(Base + Uri.EscapeDataString(userId), request, ct);
    }

    public Task<AgeDeclarationDto> DeclareAgeAsync(string userId, DeclareAgeDto request, CancellationToken ct)
    {
        return PutAsync<DeclareAgeDto, AgeDeclarationDto>(AgeDeclaration(userId), request, ct);
    }

    public Task<AgeDeclarationDto> GetAgeDeclarationAsync(string userId, CancellationToken ct)
    {
        return GetAsync<AgeDeclarationDto>(AgeDeclaration(userId), ct);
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

    public Task<RelationDto> FollowAsync(string followerId, string followeeId, CancellationToken ct)
    {
        return PutAsync<object?, RelationDto>(Following(followerId, followeeId), null, ct);
    }

    public Task UnfollowAsync(string followerId, string followeeId, CancellationToken ct)
    {
        return DeleteAsync(Following(followerId, followeeId), ct);
    }

    public Task AcceptFollowAsync(string userId, string followerId, CancellationToken ct)
    {
        return PostAsync<object?>(Follows(userId) + "/requests/" + Uri.EscapeDataString(followerId) + "/accept", null, ct);
    }

    public Task DeclineFollowAsync(string userId, string followerId, CancellationToken ct)
    {
        return DeleteAsync(Follows(userId) + "/requests/" + Uri.EscapeDataString(followerId), ct);
    }

    public Task RemoveFollowerAsync(string userId, string followerId, CancellationToken ct)
    {
        return DeleteAsync(Follows(userId) + "/followers/" + Uri.EscapeDataString(followerId), ct);
    }

    public Task<RelationDto> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct)
    {
        return GetAsync<RelationDto>("internal/follows/relation?viewerId=" + Uri.EscapeDataString(viewerId) + "&ownerId=" + Uri.EscapeDataString(ownerId), ct);
    }

    public Task<FollowCountsDto> CountFollowsAsync(string userId, CancellationToken ct)
    {
        return GetAsync<FollowCountsDto>(Follows(userId) + "/counts", ct);
    }

    public Task<FollowPageDto> ListFollowsAsync(string userId, string list, int? page, int? pageSize, CancellationToken ct)
    {
        var query = "?page=" + (page ?? 1).ToString(CultureInfo.InvariantCulture);
        if (pageSize is { } size)
        {
            query += "&pageSize=" + size.ToString(CultureInfo.InvariantCulture);
        }

        return GetAsync<FollowPageDto>(Follows(userId) + "/" + list + query, ct);
    }

    public async Task<IReadOnlyList<FollowUserDto>> ListMutualsAsync(string userId, CancellationToken ct)
    {
        return await GetAsync<List<FollowUserDto>>(Follows(userId) + "/mutuals", ct);
    }

    public Task<ReportDto> OpenReportAsync(CreateReportDto request, CancellationToken ct)
    {
        return PostAsync<CreateReportDto, ReportDto>(Reports, request, ct);
    }

    public Task<ReportPageDto> ListReportsAsync(string status, int? page, int? pageSize, CancellationToken ct)
    {
        var query = "?status=" + Uri.EscapeDataString(status) + "&page=" + (page ?? 1).ToString(CultureInfo.InvariantCulture);
        if (pageSize is { } size)
        {
            query += "&pageSize=" + size.ToString(CultureInfo.InvariantCulture);
        }

        return GetAsync<ReportPageDto>(Reports + query, ct);
    }

    public Task<ReportDto> GetReportAsync(Guid id, CancellationToken ct)
    {
        return GetAsync<ReportDto>(Reports + "/" + id.ToString("D"), ct);
    }

    public Task<ReportDto> ReviewReportAsync(Guid id, ReviewReportDto request, CancellationToken ct)
    {
        return PostAsync<ReviewReportDto, ReportDto>(Reports + "/" + id.ToString("D") + "/review", request, ct);
    }

    public Task BlockAsync(string blockerId, string blockedId, CancellationToken ct)
    {
        return PutAsync<object?>(Blocks(blockerId) + "/blocked/" + Uri.EscapeDataString(blockedId), null, ct);
    }

    public Task UnblockAsync(string blockerId, string blockedId, CancellationToken ct)
    {
        return DeleteAsync(Blocks(blockerId) + "/blocked/" + Uri.EscapeDataString(blockedId), ct);
    }

    public Task<FollowPageDto> ListBlockedAsync(string blockerId, int? page, int? pageSize, CancellationToken ct)
    {
        var query = "?page=" + (page ?? 1).ToString(CultureInfo.InvariantCulture);
        if (pageSize is { } size)
        {
            query += "&pageSize=" + size.ToString(CultureInfo.InvariantCulture);
        }

        return GetAsync<FollowPageDto>(Blocks(blockerId) + "/blocked" + query, ct);
    }

    public Task<BlockedIdsDto> GetBlockedIdsAsync(string userId, CancellationToken ct)
    {
        return GetAsync<BlockedIdsDto>(Blocks(userId) + "/ids", ct);
    }

    public Task<ProfilePhotoOwnerDto> GetPhotoOwnerAsync(Guid photoId, CancellationToken ct)
    {
        return GetAsync<ProfilePhotoOwnerDto>("internal/photo-owners/" + photoId.ToString("D"), ct);
    }

    public Task SuspendAsync(string userId, SuspendDto request, CancellationToken ct)
    {
        return PutAsync(Suspension(userId), request, ct);
    }

    public Task ReactivateAsync(string userId, CancellationToken ct)
    {
        return DeleteAsync(Suspension(userId), ct);
    }

    public Task<SuspendedUsersDto> LookupSuspendedAsync(SuspensionLookupDto request, CancellationToken ct)
    {
        return PostAsync<SuspensionLookupDto, SuspendedUsersDto>("internal/suspensions/lookup", request, ct);
    }

    public async Task<IReadOnlyList<ProfilePhotoDto>> ListPhotosAsync(string userId, CancellationToken ct)
    {
        return await GetAsync<List<ProfilePhotoDto>>(Photos(userId), ct);
    }

    public Task<ProfilePhotoDto> AddPhotoAsync(string userId, AddProfilePhotoDto request, CancellationToken ct)
    {
        return PostAsync<AddProfilePhotoDto, ProfilePhotoDto>(Photos(userId), request, ct);
    }

    public Task<ProfilePhotoDto> DeletePhotoAsync(string userId, Guid photoId, CancellationToken ct)
    {
        return DeleteAsync<ProfilePhotoDto>(Photos(userId) + "/" + photoId.ToString("D"), ct);
    }

    public async Task<IReadOnlyList<ProfilePhotoDto>> MakePrimaryPhotoAsync(string userId, Guid photoId, CancellationToken ct)
    {
        return await PostAsync<object?, List<ProfilePhotoDto>>(Photos(userId) + "/" + photoId.ToString("D") + "/primary", null, ct);
    }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return GetAsync<JsonElement>("internal/profiles/users/" + Uri.EscapeDataString(userId) + "/export", ct);
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return DeleteAsync(Base + "users/" + Uri.EscapeDataString(userId) + "/data", ct);
    }

    private static string Suspension(string userId)
    {
        return "internal/suspensions/users/" + Uri.EscapeDataString(userId);
    }

    private static string Blocks(string userId)
    {
        return "internal/blocks/users/" + Uri.EscapeDataString(userId);
    }

    private static string Follows(string userId)
    {
        return "internal/follows/users/" + Uri.EscapeDataString(userId);
    }

    private static string Following(string followerId, string followeeId)
    {
        return Follows(followerId) + "/following/" + Uri.EscapeDataString(followeeId);
    }

    private static string Photos(string userId)
    {
        return Base + Uri.EscapeDataString(userId) + "/photos";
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

    private static string AgeDeclaration(string userId)
    {
        return Base + "users/" + Uri.EscapeDataString(userId) + "/age-declaration";
    }
}
