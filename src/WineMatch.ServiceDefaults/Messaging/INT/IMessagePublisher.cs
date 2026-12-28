namespace WineMatch.ServiceDefaults.Messaging.INT;

public interface IMessagePublisher
{
    /// <summary>
    /// Publishes <paramref name="message"/> on the shared exchange with the type name as routing key and waits
    /// for the broker confirmation. Throws if the broker is unreachable or rejects the message.
    /// </summary>
    Task PublishAsync<T>(T message, string correlationId, CancellationToken ct) where T : class;
}
