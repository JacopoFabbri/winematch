using WineMatch.Api.Models.Photos;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Images;
using WineMatch.Infra.Images.INT;
using WineMatch.Infra.Storage;
using WineMatch.Infra.Storage.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed partial class PhotoSubService : IPhotoSubService
{
    private readonly IImageProcessor _images;
    private readonly IFileStorage _storage;
    private readonly ILogger<PhotoSubService> _logger;

    public PhotoSubService(IImageProcessor images, IFileStorage storage, ILogger<PhotoSubService> logger)
    {
        _images = images;
        _storage = storage;
        _logger = logger;
    }

    public async Task<byte[]> ReadAsync(Stream body, long? declaredLength, CancellationToken ct)
    {
        if (declaredLength > PhotoLimits.MaxBytes)
        {
            throw new WineMatchException(ErrorCodes.PhotoTooLarge, $"Photos are at most {PhotoLimits.MaxBytes} bytes.", StatusCodes.Status413PayloadTooLarge);
        }

        var limited = new LimitedReadStream(body, PhotoLimits.MaxBytes, ErrorCodes.PhotoTooLarge);
        using var buffer = new MemoryStream();
        await limited.CopyToAsync(buffer, ct);
        if (buffer.Length == 0)
        {
            throw Invalid("The photo is empty.", null);
        }

        return buffer.ToArray();
    }

    public Task<StoredPhoto> StoreProfilePhotoAsync(Guid photoId, byte[] content, CancellationToken ct)
    {
        return StoreAsync(content, PhotoLimits.ProfileVariants, KeyOfProfile(photoId), ct);
    }

    public Task<StoredPhoto> StoreEventPhotoAsync(Guid eventId, Guid photoId, byte[] content, CancellationToken ct)
    {
        return StoreAsync(content, PhotoLimits.PostVariants, KeyOfEvent(eventId, photoId), ct);
    }

    public Task<StoredPhoto> StoreLabelPhotoAsync(Guid drinkId, Guid imageId, byte[] content, CancellationToken ct)
    {
        return StoreAsync(content, PhotoLimits.LabelVariants, KeyOfLabel(drinkId, imageId), ct);
    }

    public Task<StoredPhoto> StorePostPhotoAsync(Guid postId, byte[] content, CancellationToken ct)
    {
        return StoreAsync(content, PhotoLimits.PostVariants, KeyOfPost(postId), ct);
    }

    public async Task<StoredFile?> OpenAsync(string key, CancellationToken ct)
    {
        try
        {
            return await _storage.OpenReadAsync(key, ct);
        }
        catch (FileStorageUnavailableException ex)
        {
            throw Unavailable(ex);
        }
    }

    public async Task DeleteAsync(IReadOnlyList<string> keys, CancellationToken ct)
    {
        foreach (var key in keys)
        {
            try
            {
                await _storage.DeleteAsync(key, ct);
            }
            catch (Exception ex) when (ex is FileStorageUnavailableException or ArgumentException)
            {
                LogDeleteFailed(ex);
            }
        }
    }

    private async Task<StoredPhoto> StoreAsync(byte[] content, ImageProcessRequest request, Func<string, string> keyOf, CancellationToken ct)
    {
        IReadOnlyList<ProcessedImage> images;
        try
        {
            images = _images.Process(content, request);
        }
        catch (ImageInvalidException ex)
        {
            throw Invalid(ex.Message, ex);
        }

        var keys = new List<string>();
        try
        {
            foreach (var image in images)
            {
                var key = keyOf(image.Name);
                using var stream = new MemoryStream(image.WebP, writable: false);
                await _storage.PutAsync(key, stream, ProcessedImage.ContentType, ct);
                keys.Add(key);
            }
        }
        catch (FileStorageUnavailableException ex)
        {
            await DeleteAsync(keys, CancellationToken.None);
            throw Unavailable(ex);
        }

        return new StoredPhoto(keys, images[0].Width, images[0].Height);
    }

    private static Func<string, string> KeyOfProfile(Guid photoId)
    {
        return variant => PhotoLimits.ProfileKey(photoId, variant);
    }

    private static Func<string, string> KeyOfLabel(Guid drinkId, Guid imageId)
    {
        return variant => PhotoLimits.LabelKey(drinkId, imageId, variant);
    }

    private static Func<string, string> KeyOfPost(Guid postId)
    {
        return _ => PhotoLimits.PostKey(postId);
    }

    private static Func<string, string> KeyOfEvent(Guid eventId, Guid photoId)
    {
        return _ => PhotoLimits.EventKey(eventId, photoId);
    }

    private static WineMatchException Invalid(string reason, Exception? inner)
    {
        return new WineMatchException(ErrorCodes.PhotoInvalid, reason, StatusCodes.Status400BadRequest, innerException: inner);
    }

    private static WineMatchException Unavailable(Exception ex)
    {
        return new WineMatchException(ErrorCodes.StorageUnavailable, "The file storage is not available.", StatusCodes.Status503ServiceUnavailable, innerException: ex);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Deleting a photo failed; it stays as an orphan")]
    private partial void LogDeleteFailed(Exception exception);
}
