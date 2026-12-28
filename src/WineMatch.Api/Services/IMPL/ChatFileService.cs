using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Storage;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed class ChatFileService : IChatFileService
{
    private readonly IChatClient _chat;
    private readonly IChatFileStorageSubService _files;
    private readonly IChatV1Mapper _mapper;
    private readonly TimeProvider _time;

    public ChatFileService(IChatClient chat, IChatFileStorageSubService files, IChatV1Mapper mapper, TimeProvider time)
    {
        _chat = chat;
        _files = files;
        _mapper = mapper;
        _time = time;
    }

    public async Task<ChatFileResult> UploadAsync(string userId, Guid chatId, Stream body, long? declaredLength, CancellationToken ct)
    {
        // Only a participant writes into a chat's folder: checked before a single byte is stored.
        await _chat.GetAsync(userId, chatId, ct);
        var fileId = Guid.CreateVersion7(_time.GetUtcNow());
        var key = ChatFileLimits.StorageKeyOf(chatId, fileId);
        var size = await _files.PutAsync(key, body, declaredLength, ct);
        try
        {
            return _mapper.ToFile(await _chat.RegisterFileAsync(userId, chatId, new RegisterChatFileDto(fileId, key, size), ct));
        }
        catch
        {
            await _files.DeleteAsync([key], CancellationToken.None);
            throw;
        }
    }

    public async Task<StoredFile> OpenAsync(string userId, Guid chatId, Guid fileId, CancellationToken ct)
    {
        var file = await _chat.GetFileAsync(userId, chatId, fileId, ct);
        return await _files.OpenAsync(file.StorageKey, ct)
            ?? throw new WineMatchException(ErrorCodes.ChatFileNotFound, "The chat file is not in the storage.", StatusCodes.Status404NotFound);
    }
}
