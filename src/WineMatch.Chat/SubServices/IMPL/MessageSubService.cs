using Microsoft.AspNetCore.Http;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.SubServices.IMPL;

public sealed class MessageSubService : IMessageSubService
{
    private readonly IMessageRepository _messages;

    public MessageSubService(IMessageRepository messages)
    {
        _messages = messages;
    }

    public ValidatedSend Validate(SendMessageRequest request, Conversation conversation, IReadOnlyList<DeviceView> participantDevices)
    {
        if (!Enum.TryParse<MessageKind>(request.Kind, ignoreCase: false, out var kind) || !Enum.IsDefined(kind))
        {
            throw Invalid("kind", FieldErrorCodes.InvalidFormat, "Unknown message kind.");
        }

        if (request.Data is not { Length: > 0 and <= ChatLimits.MessageMaxBytes } data)
        {
            throw Invalid("data", FieldErrorCodes.OutOfRange, "The message is empty or too large.");
        }

        var welcomes = request.Welcomes ?? [];
        if (kind == MessageKind.Application && welcomes.Count > 0)
        {
            throw Invalid("welcomes", FieldErrorCodes.InvalidFormat, "Only a commit can add devices.");
        }

        if (welcomes.Count > ChatLimits.MaxWelcomesPerCommit)
        {
            throw Invalid("welcomes", FieldErrorCodes.OutOfRange, "Too many welcomes.");
        }

        foreach (var welcome in welcomes)
        {
            if (welcome.Data is not { Length: > 0 and <= ChatLimits.WelcomeMaxBytes } || !participantDevices.Any(d => d.DeviceId == welcome.DeviceId))
            {
                throw Invalid("welcomes", FieldErrorCodes.InvalidFormat, "A welcome is empty, too large or not for a device of the chat.");
            }
        }

        if (request.Epoch != conversation.Epoch)
        {
            throw EpochConflict(conversation.Id, request.Epoch);
        }

        return new ValidatedSend(kind, request.Epoch, data, welcomes);
    }

    public Task<bool> HasApplicationMessageAsync(Guid conversationId, CancellationToken ct)
    {
        return _messages.HasApplicationMessageAsync(conversationId, ct);
    }

    public async Task<long> StoreAsync(Guid conversationId, Device sender, ValidatedSend send, DateTimeOffset now, CancellationToken ct)
    {
        var message = MlsMessage.Create(conversationId, sender, send.Kind, send.Epoch, send.Data, now);
        return await _messages.AddAsync(message, send.Welcomes, now, ct) ?? throw EpochConflict(conversationId, send.Epoch);
    }

    public Task<MessageList> ListAsync(Guid conversationId, long? afterSeq, int? limit, CancellationToken ct)
    {
        return _messages.ListAsync(conversationId, Math.Max(0, afterSeq ?? 0), Math.Clamp(limit ?? ChatLimits.DefaultMessageLimit, 1, ChatLimits.MaxMessageLimit), ct);
    }

    public Task<IReadOnlyList<WelcomeView>> ListWelcomesAsync(Guid deviceId, CancellationToken ct)
    {
        return _messages.ListWelcomesAsync(deviceId, ct);
    }

    public Task DeleteWelcomeAsync(Guid deviceId, Guid welcomeId, CancellationToken ct)
    {
        return _messages.DeleteWelcomeAsync(deviceId, welcomeId, ct);
    }

    private static WineMatchException EpochConflict(Guid conversationId, long epoch)
    {
        return new WineMatchException(ErrorCodes.ChatEpochConflict, $"Chat {conversationId} is not at epoch {epoch}.", StatusCodes.Status409Conflict);
    }

    private static WineMatchException Invalid(string key, string code, string message)
    {
        return new WineMatchException(
            ErrorCodes.ValidationFailed,
            message,
            extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create(key, code) } });
    }
}
