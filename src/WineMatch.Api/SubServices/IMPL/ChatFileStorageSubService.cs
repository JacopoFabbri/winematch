using WineMatch.Api.Models.Chat;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Storage;
using WineMatch.Infra.Storage.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed partial class ChatFileStorageSubService : IChatFileStorageSubService
{
    private readonly IFileStorage _storage;
    private readonly ILogger<ChatFileStorageSubService> _logger;

    public ChatFileStorageSubService(IFileStorage storage, ILogger<ChatFileStorageSubService> logger)
    {
        _storage = storage;
        _logger = logger;
    }

    public async Task<long> PutAsync(string key, Stream body, long? declaredLength, CancellationToken ct)
    {
        if (declaredLength > ChatFileLimits.MaxBytes)
        {
            throw TooLarge();
        }

        if (declaredLength == 0)
        {
            throw new WineMatchException(ErrorCodes.ValidationFailed, "The file is empty.");
        }

        var limited = new LimitedReadStream(body, ChatFileLimits.MaxBytes, ErrorCodes.ChatFileTooLarge);
        try
        {
            await _storage.PutAsync(key, limited, ChatFileLimits.ContentType, ct);
        }
        catch (FileStorageUnavailableException ex)
        {
            throw Unavailable(ex);
        }

        return limited.BytesRead;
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

    private static WineMatchException TooLarge()
    {
        return new WineMatchException(ErrorCodes.ChatFileTooLarge, $"Chat files are at most {ChatFileLimits.MaxBytes} bytes.", StatusCodes.Status413PayloadTooLarge);
    }

    private static WineMatchException Unavailable(Exception ex)
    {
        return new WineMatchException(ErrorCodes.StorageUnavailable, "The file storage is not available.", StatusCodes.Status503ServiceUnavailable, innerException: ex);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Deleting a chat file failed; it stays as an orphan")]
    private partial void LogDeleteFailed(Exception exception);
}
