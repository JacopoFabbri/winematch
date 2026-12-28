using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.ServiceDefaults.Messaging;

/// <summary>
/// Base of every consumer: one queue per consumer bound to the shared exchange, manual ack, one message at a
/// time, a DI scope per message, deduplication by message id, retries through a delay queue and a dead-letter
/// queue when the attempts are over. Exceptions with a 4xx status are not retried.
/// </summary>
/// <remarks>
/// Topology of a queue <c>q</c>: <c>q</c> (bound to the exchange), <c>q.retry</c> (TTL = retry delay, then back
/// to <c>q</c>) and <c>q.dlq</c>. It is declared in <see cref="StartAsync"/>, so it exists before the host
/// starts serving requests and before other hosted services publish.
/// </remarks>
public abstract class MessageConsumer<T> : BackgroundService where T : class
{
    internal const string AttemptHeader = "x-attempt";
    private const ushort PrefetchCount = 1;

    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<MessagingOptions> _options;
    private readonly TimeProvider _time;
    private readonly ILogger _logger;
    private IChannel? _channel;

    /// <summary>Queue name, <c>&lt;service&gt;.&lt;action-kebab&gt;</c>.</summary>
    protected abstract string QueueName { get; }

    private string RetryQueueName
    {
        get
        {
            return QueueName + ".retry";
        }
    }

    private string DeadLetterQueueName
    {
        get
        {
            return QueueName + ".dlq";
        }
    }

    protected MessageConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger logger)
    {
        _connection = connection;
        _scopeFactory = scopeFactory;
        _options = options;
        _time = time;
        _logger = logger;
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await DeclareTopologyAsync(_channel, cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        base.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Error code stored on the failure: the code of an application error, a generic one otherwise.</summary>
    internal static string ToErrorCode(Exception exception)
    {
        return exception switch
        {
            WineMatchException application => application.Code,
            _ => ErrorCodes.MessageProcessingFailed,
        };
    }

    /// <summary>Input errors (4xx) fail the same way on every attempt, so they go straight to the dead-letter queue.</summary>
    internal static bool IsRetryable(Exception exception)
    {
        return exception is not WineMatchException { StatusCode: >= 400 and < 500 };
    }

    internal static int ReadAttempt(IReadOnlyBasicProperties properties)
    {
        if (properties.Headers is null || !properties.Headers.TryGetValue(AttemptHeader, out var value) || value is null)
        {
            return 1;
        }

        return Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    /// <summary>Handles one message. Must be idempotent: a message can arrive more than once.</summary>
    protected abstract Task HandleAsync(T message, IServiceProvider services, CancellationToken ct);

    /// <summary>Called once when a message goes to the dead-letter queue; usually publishes a <c>&lt;X&gt;Failed</c> event.</summary>
    protected virtual Task OnFinalFailureAsync(T message, string errorCode, IMessagePublisher publisher, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var open = _channel ?? throw new InvalidOperationException("The consumer channel was not created in StartAsync.");
        await open.BasicQosAsync(0, PrefetchCount, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(open);
        consumer.ReceivedAsync += (_, delivery) => OnReceivedAsync(open, delivery, stoppingToken);
        await open.BasicConsumeAsync(QueueName, autoAck: false, consumer, stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Shutdown.
        }
    }

    private async Task DeclareTopologyAsync(IChannel open, CancellationToken ct)
    {
        var settings = _options.Value;
        await open.ExchangeDeclareAsync(settings.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);

        await open.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await open.QueueBindAsync(QueueName, settings.ExchangeName, MessageJson.RoutingKeyOf<T>(), cancellationToken: ct);

        var retryArguments = new Dictionary<string, object?>
        {
            ["x-message-ttl"] = (int)settings.RetryDelay.TotalMilliseconds,
            ["x-dead-letter-exchange"] = string.Empty,
            ["x-dead-letter-routing-key"] = QueueName,
        };
        await open.QueueDeclareAsync(RetryQueueName, durable: true, exclusive: false, autoDelete: false, arguments: retryArguments, cancellationToken: ct);
        await open.QueueDeclareAsync(DeadLetterQueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
    }

    private async Task OnReceivedAsync(IChannel open, BasicDeliverEventArgs delivery, CancellationToken stoppingToken)
    {
        var message = TryDeserialize(delivery);
        if (message is null)
        {
            MessageConsumerLog.Unreadable(_logger, delivery.BasicProperties.MessageId, QueueName);
            await RepublishAsync(open, delivery, DeadLetterQueueName, ReadAttempt(delivery.BasicProperties));
            await open.BasicAckAsync(delivery.DeliveryTag, false, CancellationToken.None);
            return;
        }

        var messageId = delivery.BasicProperties.MessageId ?? string.Empty;
        await using var scope = _scopeFactory.CreateAsyncScope();
        var processed = scope.ServiceProvider.GetRequiredService<IProcessedMessageStore>();

        try
        {
            if (await processed.ExistsAsync(QueueName, messageId, stoppingToken))
            {
                MessageConsumerLog.Duplicate(_logger, messageId, QueueName);
                await open.BasicAckAsync(delivery.DeliveryTag, false, CancellationToken.None);
                return;
            }

            await HandleAsync(message, scope.ServiceProvider, stoppingToken);
            await processed.MarkAsync(QueueName, messageId, _time.GetUtcNow(), CancellationToken.None);
            await open.BasicAckAsync(delivery.DeliveryTag, false, CancellationToken.None);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown: the broker redelivers the message at the next start.
            await TryNackAsync(open, delivery.DeliveryTag);
        }
        catch (Exception exception)
        {
            var publisher = scope.ServiceProvider.GetRequiredService<IMessagePublisher>();
            await HandleFailureAsync(open, delivery, message, exception, publisher);
        }
    }

    private async Task HandleFailureAsync(IChannel open, BasicDeliverEventArgs delivery, T message, Exception exception, IMessagePublisher publisher)
    {
        var attempt = ReadAttempt(delivery.BasicProperties);
        if (IsRetryable(exception) && attempt < _options.Value.MaxAttempts)
        {
            MessageConsumerLog.Retrying(_logger, exception, attempt, QueueName);
            await RepublishAsync(open, delivery, RetryQueueName, attempt + 1);
            await open.BasicAckAsync(delivery.DeliveryTag, false, CancellationToken.None);
            return;
        }

        var errorCode = ToErrorCode(exception);
        MessageConsumerLog.Failed(_logger, exception, delivery.BasicProperties.MessageId, QueueName, attempt, errorCode);
        await RepublishAsync(open, delivery, DeadLetterQueueName, attempt);
        await open.BasicAckAsync(delivery.DeliveryTag, false, CancellationToken.None);

        try
        {
            await OnFinalFailureAsync(message, errorCode, publisher, CancellationToken.None);
        }
        catch (Exception callbackException)
        {
            MessageConsumerLog.CallbackFailed(_logger, callbackException, QueueName);
        }
    }

    private static async Task RepublishAsync(IChannel open, BasicDeliverEventArgs delivery, string queueName, int attempt)
    {
        var properties = new BasicProperties(delivery.BasicProperties)
        {
            Headers = CopyHeaders(delivery.BasicProperties, attempt),
        };

        // The default exchange routes by queue name.
        await open.BasicPublishAsync(string.Empty, queueName, false, properties, delivery.Body, CancellationToken.None);
    }

    private static Dictionary<string, object?> CopyHeaders(IReadOnlyBasicProperties properties, int attempt)
    {
        var headers = properties.Headers is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(properties.Headers);
        headers[AttemptHeader] = attempt;
        return headers;
    }

    private T? TryDeserialize(BasicDeliverEventArgs delivery)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(delivery.Body.Span, MessageJson.Options);
        }
        catch (JsonException exception)
        {
            MessageConsumerLog.InvalidJson(_logger, exception, QueueName);
            return null;
        }
    }

    private async Task TryNackAsync(IChannel open, ulong deliveryTag)
    {
        try
        {
            await open.BasicNackAsync(deliveryTag, false, true, CancellationToken.None);
        }
        catch (Exception exception)
        {
            // The channel may already be closed; unacked messages are requeued by the broker anyway.
            MessageConsumerLog.NackFailed(_logger, exception, QueueName);
        }
    }
}
