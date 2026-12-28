using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Messaging.IMPL;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Options;
using RabbitMQ.Client;
using Testcontainers.RabbitMq;

namespace WineMatch.ServiceDefaults.Tests.Messaging;

/// <summary>A real broker in a container; <see cref="Connection"/> stays null when Docker is not available.</summary>
public sealed class RabbitMqFixture : IAsyncLifetime
{
    private RabbitMqContainer? _container;

    public IConnection? Connection { get; private set; }

    public async ValueTask InitializeAsync()
    {
        try
        {
            _container = new RabbitMqBuilder("rabbitmq:4-management").Build();
            await _container.StartAsync();
            var factory = new ConnectionFactory { Uri = new Uri(_container.GetConnectionString()) };
            Connection = await factory.CreateConnectionAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Connection = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Connection is not null)
        {
            await Connection.DisposeAsync();
        }

        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

/// <summary>Topology, retry, dead-letter and deduplication of <see cref="MessageConsumer{T}"/> on a real broker.</summary>
public sealed class MessageConsumerRabbitMqTests(RabbitMqFixture rabbit) : IClassFixture<RabbitMqFixture>
{
    private IConnection Broker
    {
        get
        {
            Assert.SkipWhen(rabbit.Connection is null, "Docker is not available.");
            return rabbit.Connection!;
        }
    }

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task TransientFailure_IsRetriedThenHandled()
    {
        await using var harness = await Harness.StartAsync(Broker, failures: 1, failure: () => new TimeoutException());

        await harness.Publisher.PublishAsync(new Ping("a"), "corr", CancellationToken.None);

        await Harness.WaitUntilAsync(() => harness.Consumer.Handled.Count == 1);
        Assert.Equal(2, harness.Consumer.Calls);
        Assert.Empty(harness.Consumer.FinalFailures);
    }

    [Fact]
    public async Task ClientError_GoesToDeadLetterWithoutRetry()
    {
        await using var harness = await Harness.StartAsync(Broker, failures: int.MaxValue,
            failure: () => new WineMatchException("BAD_INPUT", "bad", 400));

        await harness.Publisher.PublishAsync(new Ping("b"), "corr", CancellationToken.None);

        await Harness.WaitUntilAsync(() => !harness.Consumer.FinalFailures.IsEmpty);
        Assert.Equal(1, harness.Consumer.Calls);
        Assert.Equal("BAD_INPUT", Assert.Single(harness.Consumer.FinalFailures));
        Assert.Equal(1u, await harness.DeadLetterCountAsync());
    }

    [Fact]
    public async Task PersistentFailure_StopsAfterMaxAttempts()
    {
        await using var harness = await Harness.StartAsync(Broker, failures: int.MaxValue,
            failure: () => new InvalidOperationException("down"));

        await harness.Publisher.PublishAsync(new Ping("c"), "corr", CancellationToken.None);

        await Harness.WaitUntilAsync(() => !harness.Consumer.FinalFailures.IsEmpty);
        Assert.Equal(Harness.MaxAttempts, harness.Consumer.Calls);
        Assert.Equal(ErrorCodes.MessageProcessingFailed, Assert.Single(harness.Consumer.FinalFailures));
    }

    [Fact]
    public async Task SameMessageId_IsHandledOnce()
    {
        await using var harness = await Harness.StartAsync(Broker, failures: 0, failure: () => new TimeoutException());

        await harness.PublishRawTwiceAsync(new Ping("d"));
        await harness.Publisher.PublishAsync(new Ping("marker"), "corr", CancellationToken.None);

        await Harness.WaitUntilAsync(() => harness.Consumer.Handled.Contains("marker"));
        Assert.Equal(["d", "marker"], harness.Consumer.Handled.ToArray());
    }

    public sealed record Ping(string Value);

    private sealed class TestConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        string queueName,
        int failures,
        Func<Exception> failure)
        : MessageConsumer<Ping>(connection, scopeFactory, options, TimeProvider.System, NullLogger.Instance)
    {
        private int _calls;

        public int Calls => _calls;

        public ConcurrentQueue<string> Handled { get; } = new();

        public ConcurrentQueue<string> FinalFailures { get; } = new();

        protected override string QueueName => queueName;

        protected override Task HandleAsync(Ping message, IServiceProvider services, CancellationToken ct)
        {
            if (Interlocked.Increment(ref _calls) <= failures)
            {
                throw failure();
            }

            Handled.Enqueue(message.Value);
            return Task.CompletedTask;
        }

        protected override Task OnFinalFailureAsync(Ping message, string errorCode, IMessagePublisher publisher, CancellationToken ct)
        {
            FinalFailures.Enqueue(errorCode);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryProcessedMessageStore : IProcessedMessageStore
    {
        private readonly ConcurrentDictionary<string, bool> _processed = new();

        public Task<bool> ExistsAsync(string queueName, string messageId, CancellationToken ct) =>
            Task.FromResult(_processed.ContainsKey(queueName + ":" + messageId));

        public Task MarkAsync(string queueName, string messageId, DateTimeOffset now, CancellationToken ct)
        {
            _processed[queueName + ":" + messageId] = true;
            return Task.CompletedTask;
        }
    }

    /// <summary>A consumer on its own exchange and queue, so the tests do not see each other's messages.</summary>
    private sealed class Harness : IAsyncDisposable
    {
        public const int MaxAttempts = 3;

        private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

        private readonly IConnection _connection;
        private readonly ServiceProvider _services;
        private readonly string _queueName;
        private readonly MessagingOptions _options;

        private Harness(IConnection connection, int failures, Func<Exception> failure)
        {
            _connection = connection;
            var suffix = Guid.NewGuid().ToString("N");
            _queueName = "test." + suffix;
            _options = new MessagingOptions { ExchangeName = "test-" + suffix, MaxAttempts = MaxAttempts, RetryDelay = TimeSpan.FromSeconds(1) };
            var options = Microsoft.Extensions.Options.Options.Create(_options);

            Publisher = new RabbitMqMessagePublisher(connection, options);
            _services = new ServiceCollection()
                .AddSingleton<IProcessedMessageStore, InMemoryProcessedMessageStore>()
                .AddSingleton<IMessagePublisher>(Publisher)
                .BuildServiceProvider();
            Consumer = new TestConsumer(connection, _services.GetRequiredService<IServiceScopeFactory>(), options, _queueName, failures, failure);
        }

        public RabbitMqMessagePublisher Publisher { get; }

        public TestConsumer Consumer { get; }

        public static async Task<Harness> StartAsync(IConnection connection, int failures, Func<Exception> failure)
        {
            var harness = new Harness(connection, failures, failure);
            await harness.Consumer.StartAsync(CancellationToken.None);
            return harness;
        }

        public static async Task WaitUntilAsync(Func<bool> condition)
        {
            using var timeout = new CancellationTokenSource(Timeout);
            while (!condition())
            {
                await Task.Delay(50, timeout.Token);
            }
        }

        public async Task<uint> DeadLetterCountAsync()
        {
            await using var channel = await _connection.CreateChannelAsync();
            var queue = await channel.QueueDeclarePassiveAsync(_queueName + ".dlq");
            return queue.MessageCount;
        }

        public async Task PublishRawTwiceAsync(Ping message)
        {
            await using var channel = await _connection.CreateChannelAsync();
            var body = JsonSerializer.SerializeToUtf8Bytes(message, WebJson);
            var properties = new BasicProperties { MessageId = "fixed-id", DeliveryMode = DeliveryModes.Persistent };
            await channel.BasicPublishAsync(_options.ExchangeName, nameof(Ping), false, properties, body);
            await channel.BasicPublishAsync(_options.ExchangeName, nameof(Ping), false, properties, body);
        }

        public async ValueTask DisposeAsync()
        {
            await Consumer.StopAsync(CancellationToken.None);
            Consumer.Dispose();
            await Publisher.DisposeAsync();
            await _services.DisposeAsync();
        }
    }
}
