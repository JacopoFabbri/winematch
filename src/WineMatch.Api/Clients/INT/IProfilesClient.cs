using System.Text.Json;
using WineMatch.Api.Models.Profiles;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Clients.INT;

/// <summary>The Profiles service. Errors arrive as <c>WineMatchException</c> with the service's code.</summary>
public interface IProfilesClient
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c>.</summary>
    Task<ProfileDto> GetAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>.</summary>
    /// <summary>A few users by name, as the viewer may see them; empty for a text too short.</summary>
    Task<IReadOnlyList<ProfileMatchDto>> SearchAsync(string viewerId, string text, CancellationToken ct);

    Task<ProfileDto> SaveAsync(string userId, SaveProfileDto request, CancellationToken ct);

    /// <summary>The 18+ self-declaration. Throws <c>VALIDATION_FAILED</c> with problems on <c>birthDate</c> and <c>adult</c>.</summary>
    Task<AgeDeclarationDto> DeclareAgeAsync(string userId, DeclareAgeDto request, CancellationToken ct);

    /// <summary>Throws <c>AGE_DECLARATION_NOT_FOUND</c> (404).</summary>
    Task<AgeDeclarationDto> GetAgeDeclarationAsync(string userId, CancellationToken ct);

    Task<TasteCardPageDto> ListCardAsync(string userId, DrinkCategory category, int? page, int? pageSize, CancellationToken ct);

    Task<TasteCardSummaryDto> SummaryAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryDto> GetEntryAsync(string userId, Guid drinkId, CancellationToken ct);

    Task<TasteEntryDto> AddEntryAsync(string userId, AddTasteEntryDto request, CancellationToken ct);

    Task<TasteEntryDto> UpdateEntryAsync(string userId, Guid drinkId, TasteScoreDto request, CancellationToken ct);

    Task<TasteEntryDto> MoveEntryAsync(string userId, Guid drinkId, MoveTasteEntryDto request, CancellationToken ct);

    Task RemoveEntryAsync(string userId, Guid drinkId, CancellationToken ct);

    Task<TasteEntryDto> SaveVintageAsync(string userId, Guid drinkId, int year, TasteScoreDto request, CancellationToken ct);

    Task RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct);

    Task<TestAccountsResultDto> SeedTestAccountsAsync(TestAccountsDto request, CancellationToken ct);

    /// <summary>Throws FOLLOW_SELF or PROFILE_NOT_FOUND.</summary>
    Task<RelationDto> FollowAsync(string followerId, string followeeId, CancellationToken ct);

    Task UnfollowAsync(string followerId, string followeeId, CancellationToken ct);

    /// <summary>Throws FOLLOW_REQUEST_NOT_FOUND.</summary>
    Task AcceptFollowAsync(string userId, string followerId, CancellationToken ct);

    Task DeclineFollowAsync(string userId, string followerId, CancellationToken ct);

    Task RemoveFollowerAsync(string userId, string followerId, CancellationToken ct);

    Task<RelationDto> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct);

    Task<FollowCountsDto> CountFollowsAsync(string userId, CancellationToken ct);

    /// <summary><paramref name="list"/>: "requests", "followers" or "following".</summary>
    Task<FollowPageDto> ListFollowsAsync(string userId, string list, int? page, int? pageSize, CancellationToken ct);

    Task<IReadOnlyList<FollowUserDto>> ListMutualsAsync(string userId, CancellationToken ct);

    /// <summary>Throws VALIDATION_FAILED and REPORT_SELF (400).</summary>
    Task<ReportDto> OpenReportAsync(CreateReportDto request, CancellationToken ct);

    Task<ReportPageDto> ListReportsAsync(string status, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws REPORT_NOT_FOUND (404).</summary>
    Task<ReportDto> GetReportAsync(Guid id, CancellationToken ct);

    /// <summary>Throws REPORT_NOT_FOUND (404) and REPORT_ALREADY_REVIEWED (409).</summary>
    Task<ReportDto> ReviewReportAsync(Guid id, ReviewReportDto request, CancellationToken ct);

    /// <summary>Throws BLOCK_SELF (400).</summary>
    Task BlockAsync(string blockerId, string blockedId, CancellationToken ct);

    Task UnblockAsync(string blockerId, string blockedId, CancellationToken ct);

    Task<FollowPageDto> ListBlockedAsync(string blockerId, int? page, int? pageSize, CancellationToken ct);

    Task<BlockedIdsDto> GetBlockedIdsAsync(string userId, CancellationToken ct);

    /// <summary>Whose photo it is, from its id alone. Throws PROFILE_PHOTO_NOT_FOUND (404).</summary>
    Task<ProfilePhotoOwnerDto> GetPhotoOwnerAsync(Guid photoId, CancellationToken ct);

    /// <summary>Idempotent. Throws SUSPEND_SELF (400).</summary>
    Task SuspendAsync(string userId, SuspendDto request, CancellationToken ct);

    /// <summary>Idempotent.</summary>
    Task ReactivateAsync(string userId, CancellationToken ct);

    Task<SuspendedUsersDto> LookupSuspendedAsync(SuspensionLookupDto request, CancellationToken ct);

    Task<IReadOnlyList<ProfilePhotoDto>> ListPhotosAsync(string userId, CancellationToken ct);

    /// <summary>Throws PROFILE_PHOTO_LIMIT_REACHED or VALIDATION_FAILED.</summary>
    Task<ProfilePhotoDto> AddPhotoAsync(string userId, AddProfilePhotoDto request, CancellationToken ct);

    /// <summary>Throws PROFILE_PHOTO_NOT_FOUND.</summary>
    Task<ProfilePhotoDto> DeletePhotoAsync(string userId, Guid photoId, CancellationToken ct);

    /// <summary>Throws PROFILE_PHOTO_NOT_FOUND.</summary>
    Task<IReadOnlyList<ProfilePhotoDto>> MakePrimaryPhotoAsync(string userId, Guid photoId, CancellationToken ct);

    /// <summary>The cards in the order of the ids, users without a profile left out.</summary>
    Task<IReadOnlyList<ProfileCardDto>> GetCardsAsync(ProfileCardsDto request, CancellationToken ct);

    /// <summary>Deletes every datum of the user (idempotent): the account deletion of the gateway.</summary>
    Task DeleteUserDataAsync(string userId, CancellationToken ct);

    /// <summary>Everything the service keeps about the user, as it writes it (for the user's download).</summary>
    Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct);
}
