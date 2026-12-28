using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.ServiceDefaults.Messaging.IMPL;

/// <summary>
/// Publishes on a single channel with publisher confirmations: a publish returns only when the broker has
/// stored the message. The channel is not thread-safe, so publishes are serialized.
/// </summary>
public sealed class RabbitMqMessagePublisher : IMessagePublisher, IAsyncDisposable
{
    private readonly IConnection _connection;
    private readonly IOptions<MessagingOptions> _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IChannel? _channel;

    public RabbitMqMessagePublisher(IConnection connection, IOptions<MessagingOptions> options)
    {
        _connection = connection;
        _options = options;
    }

    public async Task PublishAsync<T>(T message, string correlationId, CancellationToken ct) where T : class
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message, MessageJson.Options);
        var properties = NewProperties<T>(correlationId);

        await _gate.WaitAsync(ct);
        try
        {
            var open = await GetChannelAsync(ct);
            await open.BasicPublishAsync(_options.Value.ExchangeName, MessageJson.RoutingKeyOf<T>(), false, properties, body, ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }

        _gate.Dispose();
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken ct)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        var channelOptions = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        _channel = await _connection.CreateChannelAsync(channelOptions, ct);
        await _channel.ExchangeDeclareAsync(_options.Value.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);
        return _channel;
    }

    private static BasicProperties NewProperties<T>(string correlationId)
    {
        return new BasicProperties
        {
            MessageId = Guid.NewGuid().ToString("N"),
            CorrelationId = correlationId,
            ContentType = MessageJson.ContentType,
            DeliveryMode = DeliveryModes.Persistent,
            Type = MessageJson.RoutingKeyOf<T>(),
        };
    }
}
