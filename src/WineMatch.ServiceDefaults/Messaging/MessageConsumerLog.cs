using Microsoft.Extensions.Logging;

namespace WineMatch.ServiceDefaults.Messaging;

/// <summary>Log messages of <see cref="MessageConsumer{T}"/>, outside the generic class for the source generator.</summary>
internal static partial class MessageConsumerLog
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Discarding unreadable message {MessageId} from {Queue}")]
    public static partial void Unreadable(ILogger logger, string? messageId, string queue);

    [LoggerMessage(Level = LogLevel.Information, Message = "Skipping duplicate message {MessageId} on {Queue}")]
    public static partial void Duplicate(ILogger logger, string messageId, string queue);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Attempt {Attempt} on {Queue} failed; retrying")]
    public static partial void Retrying(ILogger logger, Exception exception, int attempt, string queue);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} on {Queue} failed after {Attempt} attempts with {ErrorCode}")]
    public static partial void Failed(ILogger logger, Exception exception, string? messageId, string queue, int attempt, string errorCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Final failure callback of {Queue} failed")]
    public static partial void CallbackFailed(ILogger logger, Exception exception, string queue);

    [LoggerMessage(Level = LogLevel.Error, Message = "Invalid JSON in message on {Queue}")]
    public static partial void InvalidJson(ILogger logger, Exception exception, string queue);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Nack during shutdown failed on {Queue}")]
    public static partial void NackFailed(ILogger logger, Exception exception, string queue);
}
