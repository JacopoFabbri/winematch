using Microsoft.AspNetCore.Http;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.SubServices.IMPL;

public sealed class ChatFileSubService : IChatFileSubService
{
    private readonly IChatFileRepository _files;

    public ChatFileSubService(IChatFileRepository files)
    {
        _files = files;
    }

    public async Task<FileView> RegisterAsync(Guid conversationId, string uploaderId, RegisterFileRequest request, DateTimeOffset now, CancellationToken ct)
    {
        if (request.FileId == Guid.Empty || string.IsNullOrWhiteSpace(request.StorageKey) || request.StorageKey.Length > ChatLimits.StorageKeyMaxLength || request.Size <= 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The file reference is not valid.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("storageKey", FieldErrorCodes.InvalidFormat) } });
        }

        var file = ChatFile.Create(conversationId, uploaderId, request, now);
        await _files.AddAsync(file, ct);
        return file.ToView();
    }

    public async Task<FileView> GetAsync(Guid conversationId, Guid fileId, CancellationToken ct)
    {
        var file = await _files.FindAsync(conversationId, fileId, ct)
            ?? throw new WineMatchException(ErrorCodes.ChatFileNotFound, $"File {fileId} not found in chat {conversationId}.", StatusCodes.Status404NotFound);
        return file.ToView();
    }
}
