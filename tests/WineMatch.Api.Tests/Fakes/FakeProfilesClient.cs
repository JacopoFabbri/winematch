using System.Text.Json;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Profiles;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>Profiles in memory; the card is a plain list per user, appended in order.</summary>
public sealed class FakeProfilesClient : IProfilesClient
{
    private readonly Dictionary<string, ProfileDto> _profiles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AgeDeclarationDto> _declarations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<TasteEntryDto>> _cards = new(StringComparer.Ordinal);
    private readonly HashSet<(string Follower, string Followee)> _accepted = [];
    private readonly Dictionary<string, List<ProfilePhotoDto>> _photos = new(StringComparer.Ordinal);
    private readonly HashSet<(string Blocker, string Blocked)> _blocks = [];
    private readonly Dictionary<Guid, ReportDto> _reports = [];
    private readonly HashSet<string> _suspended = new(StringComparer.Ordinal);

    /// <summary>The suspension lookup fails, as if Profiles were down.</summary>
    public bool FailSuspensionLookup { get; set; }

    public Task<ProfilePhotoOwnerDto> GetPhotoOwnerAsync(Guid photoId, CancellationToken ct)
    {
        lock (_profiles)
        {
            foreach (var (userId, photos) in _photos)
            {
                if (photos.Exists(p => p.Id == photoId))
                {
                    return Task.FromResult(new ProfilePhotoOwnerDto(photoId, userId));
                }
            }
        }

        throw new WineMatchException(ErrorCodes.ProfilePhotoNotFound, "missing", StatusCodes.Status404NotFound);
    }

    public Task SuspendAsync(string userId, SuspendDto request, CancellationToken ct)
    {
        if (userId == request.SuspendedBy)
        {
            throw new WineMatchException(ErrorCodes.SuspendSelf, "self", StatusCodes.Status400BadRequest);
        }

        lock (_suspended)
        {
            _suspended.Add(userId);
        }

        return Task.CompletedTask;
    }

    public Task ReactivateAsync(string userId, CancellationToken ct)
    {
        lock (_suspended)
        {
            _suspended.Remove(userId);
        }

        return Task.CompletedTask;
    }

    public Task<SuspendedUsersDto> LookupSuspendedAsync(SuspensionLookupDto request, CancellationToken ct)
    {
        if (FailSuspensionLookup)
        {
            throw new WineMatchException(ErrorCodes.ServiceUnavailable, "Profiles down.", StatusCodes.Status503ServiceUnavailable);
        }

        lock (_suspended)
        {
            return Task.FromResult(new SuspendedUsersDto(request.UserIds.Where(_suspended.Contains).ToList()));
        }
    }

    /// <summary>An accepted follow: <paramref name="follower"/> sees the photos and posts of <paramref name="followee"/>.</summary>
    public void Follow(string follower, string followee)
    {
        lock (_profiles)
        {
            _accepted.Add((follower, followee));
        }
    }

    public bool CanSee(string viewerId, string ownerId)
    {
        lock (_profiles)
        {
            return viewerId == ownerId || _accepted.Contains((viewerId, ownerId));
        }
    }

    public void AddProfile(ProfileDto profile)
    {
        lock (_profiles)
        {
            _profiles[profile.UserId] = profile;
        }
    }

    public void AddEntry(string userId, TasteEntryDto entry)
    {
        lock (_profiles)
        {
            Card(userId).Add(entry);
        }
    }

    public Task<ProfileDto> GetAsync(string userId, CancellationToken ct)
    {
        lock (_profiles)
        {
            if (_profiles.TryGetValue(userId, out var profile))
            {
                return Task.FromResult(profile);
            }
        }

        throw new WineMatchException(ErrorCodes.ProfileNotFound, "missing", StatusCodes.Status404NotFound);
    }

    public Task<IReadOnlyList<ProfileMatchDto>> SearchAsync(string viewerId, string text, CancellationToken ct)
    {
        lock (_profiles)
        {
            var found = _profiles.Values
                .Where(p => p.UserId != viewerId && p.DisplayName.Contains(text, StringComparison.OrdinalIgnoreCase))
                .Select(p => new ProfileMatchDto(p.UserId, p.DisplayName, p.City.Name))
                .ToList();
            return Task.FromResult<IReadOnlyList<ProfileMatchDto>>(found);
        }
    }

    /// <summary>Same checks as Profiles: 18+ birth date and the ticked box, else VALIDATION_FAILED with the problems.</summary>
    public Task<AgeDeclarationDto> DeclareAgeAsync(string userId, DeclareAgeDto request, CancellationToken ct)
    {
        var problems = new List<FieldProblem>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.BirthDate is not { } birthDate)
        {
            problems.Add(FieldProblem.Create("birthDate", FieldErrorCodes.Required));
        }
        else if (new BirthDate(birthDate).AgeOn(today) < 18)
        {
            problems.Add(FieldProblem.Create("birthDate", FieldErrorCodes.OutOfRange));
        }

        if (!request.Adult)
        {
            problems.Add(FieldProblem.Create("adult", FieldErrorCodes.Required));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "invalid",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        var declaration = new AgeDeclarationDto(userId, request.BirthDate!.Value, DateTimeOffset.UtcNow);
        _declarations[userId] = declaration;
        return Task.FromResult(declaration);
    }

    public Task<AgeDeclarationDto> GetAgeDeclarationAsync(string userId, CancellationToken ct)
    {
        if (!_declarations.TryGetValue(userId, out var declaration))
        {
            throw new WineMatchException(ErrorCodes.AgeDeclarationNotFound, "none", StatusCodes.Status404NotFound);
        }

        return Task.FromResult(declaration);
    }

    public Task<ProfileDto> SaveAsync(string userId, SaveProfileDto request, CancellationToken ct)
    {
        var profile = new ProfileDto(userId, request.DisplayName!, request.BirthDate!.Value, request.Gender, request.City!, request.Bio, DateTimeOffset.UtcNow);
        AddProfile(profile);
        return Task.FromResult(profile);
    }

    public Task<TasteCardPageDto> ListCardAsync(string userId, DrinkCategory category, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_profiles)
        {
            var items = Card(userId).Where(e => e.Category == category).ToList();
            return Task.FromResult(new TasteCardPageDto(items, 1, 20, items.Count));
        }
    }

    public Task<TasteCardSummaryDto> SummaryAsync(string userId, CancellationToken ct)
    {
        lock (_profiles)
        {
            var card = Card(userId);
            return Task.FromResult(new TasteCardSummaryDto(
                card.Count(e => e.Category == DrinkCategory.Wine),
                card.Count(e => e.Category == DrinkCategory.Beer),
                card.Count(e => e.Category == DrinkCategory.Amaro)));
        }
    }

    public Task<TasteEntryDto> GetEntryAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        lock (_profiles)
        {
            var entry = Card(userId).Find(e => e.DrinkId == drinkId);
            if (entry is not null)
            {
                return Task.FromResult(entry);
            }
        }

        throw new WineMatchException(ErrorCodes.TasteEntryNotFound, "missing", StatusCodes.Status404NotFound);
    }

    public Task<TasteEntryDto> AddEntryAsync(string userId, AddTasteEntryDto request, CancellationToken ct)
    {
        lock (_profiles)
        {
            var entry = new TasteEntryDto(request.DrinkId, DrinkCategory.Wine, Card(userId).Count + 1, request.Score, request.Note, []);
            Card(userId).Add(entry);
            return Task.FromResult(entry);
        }
    }

    public Task<TasteEntryDto> UpdateEntryAsync(string userId, Guid drinkId, TasteScoreDto request, CancellationToken ct)
    {
        return GetEntryAsync(userId, drinkId, ct);
    }

    public Task<TasteEntryDto> MoveEntryAsync(string userId, Guid drinkId, MoveTasteEntryDto request, CancellationToken ct)
    {
        return GetEntryAsync(userId, drinkId, ct);
    }

    public Task RemoveEntryAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        lock (_profiles)
        {
            Card(userId).RemoveAll(e => e.DrinkId == drinkId);
        }

        return Task.CompletedTask;
    }

    public Task<TasteEntryDto> SaveVintageAsync(string userId, Guid drinkId, int year, TasteScoreDto request, CancellationToken ct)
    {
        return GetEntryAsync(userId, drinkId, ct);
    }

    public Task RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task<TestAccountsResultDto> SeedTestAccountsAsync(TestAccountsDto request, CancellationToken ct)
    {
        return Task.FromResult(new TestAccountsResultDto(2, 0, 0));
    }

    public Task<IReadOnlyList<ProfileCardDto>> GetCardsAsync(ProfileCardsDto request, CancellationToken ct)
    {
        lock (_profiles)
        {
            List<ProfileCardDto> cards = [];
            foreach (var id in request.UserIds)
            {
                if (!_profiles.TryGetValue(id, out var profile))
                {
                    continue;
                }

                var card = Card(id);
                var top = card
                    .Where(e => e.Position <= (request.PerCategory ?? 5))
                    .Select(e => new RankedDrinkDto(id, e.DrinkId, e.Category, e.Position, e.Score))
                    .ToList();
                var counts = new TasteCardSummaryDto(
                    card.Count(e => e.Category == DrinkCategory.Wine),
                    card.Count(e => e.Category == DrinkCategory.Beer),
                    card.Count(e => e.Category == DrinkCategory.Amaro));
                cards.Add(new ProfileCardDto(profile, counts, top));
            }

            return Task.FromResult<IReadOnlyList<ProfileCardDto>>(cards);
        }
    }

    public Task<RelationDto> FollowAsync(string followerId, string followeeId, CancellationToken ct)
    {
        if (followerId == followeeId)
        {
            throw new WineMatchException(ErrorCodes.FollowSelf, "self", StatusCodes.Status400BadRequest);
        }

        return Task.FromResult(new RelationDto(CanSee(followerId, followeeId) ? "Accepted" : "Pending", "None", CanSee(followerId, followeeId)));
    }

    public Task UnfollowAsync(string followerId, string followeeId, CancellationToken ct)
    {
        lock (_profiles)
        {
            _accepted.Remove((followerId, followeeId));
        }

        return Task.CompletedTask;
    }

    public Task AcceptFollowAsync(string userId, string followerId, CancellationToken ct)
    {
        Follow(followerId, userId);
        return Task.CompletedTask;
    }

    public Task DeclineFollowAsync(string userId, string followerId, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task RemoveFollowerAsync(string userId, string followerId, CancellationToken ct)
    {
        return UnfollowAsync(followerId, userId, ct);
    }

    public Task<RelationDto> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct)
    {
        var outgoing = CanSee(viewerId, ownerId) ? "Accepted" : "None";
        var incoming = CanSee(ownerId, viewerId) ? "Accepted" : "None";
        return Task.FromResult(new RelationDto(outgoing, incoming, CanSee(viewerId, ownerId)));
    }

    public Task<FollowCountsDto> CountFollowsAsync(string userId, CancellationToken ct)
    {
        lock (_profiles)
        {
            return Task.FromResult(new FollowCountsDto(_accepted.Count(f => f.Followee == userId), _accepted.Count(f => f.Follower == userId), 0));
        }
    }

    public Task<FollowPageDto> ListFollowsAsync(string userId, string list, int? page, int? pageSize, CancellationToken ct)
    {
        return Task.FromResult(new FollowPageDto([], page ?? 1, pageSize ?? 20, 0));
    }

    public Task<IReadOnlyList<FollowUserDto>> ListMutualsAsync(string userId, CancellationToken ct)
    {
        lock (_profiles)
        {
            IReadOnlyList<FollowUserDto> mutuals = _accepted
                .Where(f => f.Follower == userId && _accepted.Contains((f.Followee, userId)))
                .Select(f => new FollowUserDto(f.Followee, _profiles.TryGetValue(f.Followee, out var p) ? p.DisplayName : f.Followee, DateTimeOffset.UtcNow))
                .ToList();
            return Task.FromResult(mutuals);
        }
    }

    /// <summary>Like Profiles: one open report per reporter and target, own content is REPORT_SELF.</summary>
    public Task<ReportDto> OpenReportAsync(CreateReportDto request, CancellationToken ct)
    {
        if (request.ReporterId == request.OwnerId)
        {
            throw new WineMatchException(ErrorCodes.ReportSelf, "self", StatusCodes.Status400BadRequest);
        }

        lock (_reports)
        {
            var open = _reports.Values.FirstOrDefault(r => r.ReporterId == request.ReporterId && r.TargetType == request.TargetType && r.TargetId == request.TargetId && r.Status == "Open");
            if (open is not null)
            {
                return Task.FromResult(open);
            }

            var report = new ReportDto(request.Id, request.ReporterId, request.TargetType, request.TargetId!, request.ParentId, request.OwnerId!, request.Reason, request.Note, request.Excerpt, request.Evidence, "Open", DateTimeOffset.UtcNow, null, null);
            _reports[report.Id] = report;
            return Task.FromResult(report);
        }
    }

    public Task<ReportPageDto> ListReportsAsync(string status, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_reports)
        {
            var items = _reports.Values.Where(r => r.Status == status).OrderBy(r => r.CreatedAt).ToList();
            return Task.FromResult(new ReportPageDto(items, page ?? 1, pageSize ?? 20, items.Count));
        }
    }

    public Task<ReportDto> GetReportAsync(Guid id, CancellationToken ct)
    {
        lock (_reports)
        {
            return _reports.TryGetValue(id, out var report)
                ? Task.FromResult(report)
                : throw new WineMatchException(ErrorCodes.ReportNotFound, "missing", StatusCodes.Status404NotFound);
        }
    }

    public Task<ReportDto> ReviewReportAsync(Guid id, ReviewReportDto request, CancellationToken ct)
    {
        lock (_reports)
        {
            if (!_reports.TryGetValue(id, out var report))
            {
                throw new WineMatchException(ErrorCodes.ReportNotFound, "missing", StatusCodes.Status404NotFound);
            }

            if (report.Status != "Open")
            {
                throw new WineMatchException(ErrorCodes.ReportAlreadyReviewed, "reviewed", StatusCodes.Status409Conflict);
            }

            var status = request.Decision == "Dismiss" ? "Dismissed" : "ActionTaken";
            var reviewed = report with { Status = status, ReviewedBy = request.ReviewerId, ReviewedAt = DateTimeOffset.UtcNow };
            _reports[id] = reviewed;
            return Task.FromResult(reviewed);
        }
    }

    /// <summary>Like Profiles: the follows between the two go away; blocking yourself is BLOCK_SELF.</summary>
    public Task BlockAsync(string blockerId, string blockedId, CancellationToken ct)
    {
        if (blockerId == blockedId)
        {
            throw new WineMatchException(ErrorCodes.BlockSelf, "self", StatusCodes.Status400BadRequest);
        }

        lock (_profiles)
        {
            _blocks.Add((blockerId, blockedId));
            _accepted.Remove((blockerId, blockedId));
            _accepted.Remove((blockedId, blockerId));
        }

        return Task.CompletedTask;
    }

    public Task UnblockAsync(string blockerId, string blockedId, CancellationToken ct)
    {
        lock (_profiles)
        {
            _blocks.Remove((blockerId, blockedId));
        }

        return Task.CompletedTask;
    }

    public Task<FollowPageDto> ListBlockedAsync(string blockerId, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_profiles)
        {
            var items = _blocks.Where(b => b.Blocker == blockerId).Select(b => new FollowUserDto(b.Blocked, _profiles.GetValueOrDefault(b.Blocked)?.DisplayName ?? string.Empty, DateTimeOffset.UtcNow)).ToList();
            return Task.FromResult(new FollowPageDto(items, page ?? 1, pageSize ?? 20, items.Count));
        }
    }

    public Task<BlockedIdsDto> GetBlockedIdsAsync(string userId, CancellationToken ct)
    {
        lock (_profiles)
        {
            var blocked = _blocks.Where(b => b.Blocker == userId).Select(b => b.Blocked).ToList();
            var blockedBy = _blocks.Where(b => b.Blocked == userId).Select(b => b.Blocker).ToList();
            return Task.FromResult(new BlockedIdsDto(blocked, blockedBy));
        }
    }

    public Task<IReadOnlyList<ProfilePhotoDto>> ListPhotosAsync(string userId, CancellationToken ct)
    {
        lock (_profiles)
        {
            return Task.FromResult<IReadOnlyList<ProfilePhotoDto>>(Photos(userId).ToList());
        }
    }

    public Task<ProfilePhotoDto> AddPhotoAsync(string userId, AddProfilePhotoDto request, CancellationToken ct)
    {
        lock (_profiles)
        {
            var photos = Photos(userId);
            if (photos.Count >= 6)
            {
                throw new WineMatchException(ErrorCodes.ProfilePhotoLimitReached, "limit", StatusCodes.Status409Conflict);
            }

            var photo = new ProfilePhotoDto(request.Id, photos.Count, request.Width, request.Height, DateTimeOffset.UtcNow);
            photos.Add(photo);
            return Task.FromResult(photo);
        }
    }

    public Task<ProfilePhotoDto> DeletePhotoAsync(string userId, Guid photoId, CancellationToken ct)
    {
        lock (_profiles)
        {
            var photos = Photos(userId);
            var photo = photos.Find(p => p.Id == photoId) ?? throw new WineMatchException(ErrorCodes.ProfilePhotoNotFound, "missing", StatusCodes.Status404NotFound);
            photos.Remove(photo);
            return Task.FromResult(photo);
        }
    }

    public Task<IReadOnlyList<ProfilePhotoDto>> MakePrimaryPhotoAsync(string userId, Guid photoId, CancellationToken ct)
    {
        lock (_profiles)
        {
            var photos = Photos(userId);
            var photo = photos.Find(p => p.Id == photoId) ?? throw new WineMatchException(ErrorCodes.ProfilePhotoNotFound, "missing", StatusCodes.Status404NotFound);
            photos.Remove(photo);
            photos.Insert(0, photo);
            return Task.FromResult<IReadOnlyList<ProfilePhotoDto>>(photos.Select((p, i) => p with { Position = i }).ToList());
        }
    }

    private List<ProfilePhotoDto> Photos(string userId)
    {
        if (!_photos.TryGetValue(userId, out var photos))
        {
            photos = [];
            _photos[userId] = photos;
        }

        return photos;
    }

    private List<TasteEntryDto> Card(string userId)
    {
        if (!_cards.TryGetValue(userId, out var card))
        {
            card = [];
            _cards[userId] = card;
        }

        return card;
    }

    public List<string> DeletedUsers { get; } = [];

    /// <summary>What the service would export; by default an object naming the user.</summary>
    public JsonElement? Export { get; set; }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(Export ?? JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["userId"] = userId }));
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        DeletedUsers.Add(userId);
        _profiles.Remove(userId);
        _cards.Remove(userId);
        _photos.Remove(userId);
        return Task.CompletedTask;
    }
}
