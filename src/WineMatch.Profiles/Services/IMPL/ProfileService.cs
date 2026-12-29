using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.Services.IMPL;

public sealed class ProfileService : IProfileService
{
    private readonly IProfileDraftSubService _draft;
    private readonly IProfileStoreSubService _store;
    private readonly IProfileSearchSubService _search;
    private readonly IUserDataSubService _userData;
    private readonly ITestAccountSeedSubService _testAccounts;
    private readonly IProfileFeedSubService _feed;
    private readonly IProfileChangeSubService _changes;
    private readonly IDrinkCountSubService _drinkCounts;
    private readonly TimeProvider _time;

    public ProfileService(
        IProfileDraftSubService draft,
        IProfileStoreSubService store,
        IProfileSearchSubService search,
        IUserDataSubService userData,
        ITestAccountSeedSubService testAccounts,
        IProfileFeedSubService feed,
        IProfileChangeSubService changes,
        IDrinkCountSubService drinkCounts,
        TimeProvider time)
    {
        _draft = draft;
        _store = store;
        _search = search;
        _userData = userData;
        _testAccounts = testAccounts;
        _feed = feed;
        _changes = changes;
        _drinkCounts = drinkCounts;
        _time = time;
    }

    public Task<ProfileView> GetAsync(string userId, CancellationToken ct)
    {
        return _store.GetAsync(userId, ct);
    }

    public async Task<ProfileView> SaveAsync(string userId, SaveProfileRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var draft = _draft.Validate(request, DateOnly.FromDateTime(now.UtcDateTime));
        var saved = await _store.SaveAsync(userId, draft, now, ct);
        await _changes.PublishAsync(userId, now, ct);
        return saved;
    }

    public Task<IReadOnlyList<ProfileMatch>> SearchAsync(string viewerId, string? text, CancellationToken ct)
    {
        return _search.SearchAsync(viewerId, text, ct);
    }

    public async Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        var drinks = await _drinkCounts.ListDrinkIdsAsync(userId, ct);
        var deleted = await _userData.DeleteAsync(userId, ct);
        var now = _time.GetUtcNow();
        await _changes.PublishAsync(userId, now, ct);
        await _drinkCounts.PublishAsync(drinks, now, ct);
        return deleted;
    }

    public async Task<TestAccountsResult> SeedTestAccountsAsync(TestAccountsRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var result = await _testAccounts.SeedAsync(request, now, ct);
        await _changes.PublishAsync(request.ProvaUserId, now, ct);
        await _changes.PublishAsync(request.Prova2UserId, now, ct);
        return result;
    }

    public Task<DiscoverySnapshot> GetSnapshotAsync(string userId, CancellationToken ct)
    {
        return _feed.GetSnapshotAsync(userId, ct);
    }

    public Task<DiscoverySnapshotPage> ListChangesAsync(DateTimeOffset? afterChangedAt, string? afterUserId, int? limit, CancellationToken ct)
    {
        return _feed.ListChangesAsync(ChangesRequest.Create(afterChangedAt, afterUserId, limit), ct);
    }

    public Task<IReadOnlyList<ProfileCard>> GetCardsAsync(ProfileCardsRequest request, CancellationToken ct)
    {
        return _feed.GetCardsAsync(request, ct);
    }
}
