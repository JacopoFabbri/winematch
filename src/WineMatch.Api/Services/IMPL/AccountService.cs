using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Account;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed partial class AccountService : IAccountService
{
    private readonly IProfilesClient _profiles;
    private readonly ISocialClient _social;
    private readonly IEventsClient _events;
    private readonly IChatClient _chat;
    private readonly IDiscoveryClient _discovery;
    private readonly INotificationsClient _notifications;
    private readonly ICatalogClient _catalog;
    private readonly IIdentityAdminClient _identity;
    private readonly IPhotoSubService _photos;
    private readonly IAccountExportSubService _export;
    private readonly ILogger<AccountService> _logger;

    public AccountService(
        IProfilesClient profiles,
        ISocialClient social,
        IEventsClient events,
        IChatClient chat,
        IDiscoveryClient discovery,
        INotificationsClient notifications,
        ICatalogClient catalog,
        IIdentityAdminClient identity,
        IPhotoSubService photos,
        IAccountExportSubService export,
        ILogger<AccountService> logger)
    {
        _profiles = profiles;
        _social = social;
        _events = events;
        _chat = chat;
        _discovery = discovery;
        _notifications = notifications;
        _catalog = catalog;
        _identity = identity;
        _photos = photos;
        _export = export;
        _logger = logger;
    }

    public async Task DeleteAsync(string userId, CancellationToken ct)
    {
        await _identity.EnsureAvailableAsync(ct);
        var keys = ProfilePhotoKeys(await ListPhotosAsync(userId, ct));
        var social = await _social.DeleteUserDataAsync(userId, ct);
        var events = await _events.DeleteUserDataAsync(userId, ct);
        await _chat.DeleteUserDataAsync(userId, ct);
        await _discovery.DeleteUserDataAsync(userId, ct);
        await _notifications.DeleteUserDataAsync(userId, ct);
        await _catalog.DeleteUserDataAsync(userId, ct);
        // Profiles last: until here the name of the user still shows where the other services need it.
        await _profiles.DeleteUserDataAsync(userId, ct);
        AddPostKeys(keys, social.PostIds);
        AddEventKeys(keys, events.Photos);
        await _photos.DeleteAsync(keys, ct);
        // The account last: if anything above fails the user can sign in and try again.
        await _identity.DeleteUserAsync(userId, ct);
        LogDeleted(userId, keys.Count);
    }

    public async Task<Stream> ExportAsync(string userId, CancellationToken ct)
    {
        var profiles = await _profiles.ExportUserDataAsync(userId, ct);
        var social = await _social.ExportUserDataAsync(userId, ct);
        var events = await _events.ExportUserDataAsync(userId, ct);
        var chat = await _chat.ExportUserDataAsync(userId, ct);
        var discovery = await _discovery.ExportUserDataAsync(userId, ct);
        var notifications = await _notifications.ExportUserDataAsync(userId, ct);
        var catalog = await _catalog.ExportUserDataAsync(userId, ct);
        var parts = new List<AccountExportPart>
        {
            new("profile", profiles),
            new("posts", social),
            new("events", events),
            new("chats", chat),
            new("pool", discovery),
            new("notifications", notifications),
            new("catalog-proposals", catalog),
        };
        var files = _export.PhotosOf(profiles, social, events);
        var archive = await _export.WriteAsync(parts, files, ct);
        LogExported(userId, files.Count);
        return archive;
    }

    /// <summary>Without a profile there are no photos: the account can still be deleted.</summary>
    private async Task<IReadOnlyList<ProfilePhotoDto>> ListPhotosAsync(string userId, CancellationToken ct)
    {
        try
        {
            return await _profiles.ListPhotosAsync(userId, ct);
        }
        catch (WineMatchException error) when (error.StatusCode == StatusCodes.Status404NotFound)
        {
            return [];
        }
    }

    private static List<string> ProfilePhotoKeys(IReadOnlyList<ProfilePhotoDto> photos)
    {
        var keys = new List<string>();
        foreach (var photo in photos)
        {
            keys.Add(PhotoLimits.ProfileKey(photo.Id, PhotoLimits.Full));
            keys.Add(PhotoLimits.ProfileKey(photo.Id, PhotoLimits.Thumb));
        }

        return keys;
    }

    private static void AddPostKeys(List<string> keys, IReadOnlyList<Guid> postIds)
    {
        foreach (var postId in postIds)
        {
            keys.Add(PhotoLimits.PostKey(postId));
        }
    }

    private static void AddEventKeys(List<string> keys, IReadOnlyList<DeletedEventPhotoDto> photos)
    {
        foreach (var photo in photos)
        {
            keys.Add(PhotoLimits.EventKey(photo.EventId, photo.PhotoId));
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Data of {UserId} exported with {Files} photos")]
    private partial void LogExported(string userId, int files);

    [LoggerMessage(Level = LogLevel.Information, Message = "Account {UserId} deleted with {Files} files")]
    private partial void LogDeleted(string userId, int files);
}
