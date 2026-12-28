using System.Collections.Concurrent;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Notifications.Tests.Fakes;

/// <summary>Keeps the published messages instead of sending them; <see cref="Fail"/> simulates the broker down.</summary>
public sealed class RecordingMessagePublisher : IMessagePublisher
{
    public ConcurrentQueue<object> Messages { get; } = new();

    public bool Fail { get; set; }

    public Task PublishAsync<T>(T message, string correlationId, CancellationToken ct) where T : class
    {
        if (Fail)
        {
            throw new HttpRequestException("Broker unreachable (test).");
        }

        Messages.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<T> OfType<T>()
    {
        return Messages.OfType<T>().ToList();
    }
}
