using System.Threading.Channels;
using WineMatch.Api.Models.Live;

namespace WineMatch.Api.SubServices;

/// <summary>One open page: its own bounded queue, so a slow page drops its oldest events and blocks nobody.</summary>
public sealed class LiveSubscription : IDisposable
{
    private readonly Channel<LiveEvent> _channel;
    private readonly Action<LiveSubscription> _onDispose;
    private int _disposed;

    public string UserId { get; }

    public LiveSubscription(string userId, int capacity, Action<LiveSubscription> onDispose)
    {
        UserId = userId;
        _onDispose = onDispose;
        _channel = Channel.CreateBounded<LiveEvent>(new BoundedChannelOptions(capacity) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });
    }

    public void Write(LiveEvent liveEvent)
    {
        _channel.Writer.TryWrite(liveEvent);
    }

    /// <summary>The next event, or null when <paramref name="idle"/> passes without one (time for a ping).</summary>
    public async Task<LiveEvent?> NextAsync(TimeSpan idle, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(idle);
        try
        {
            return await _channel.Reader.ReadAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _channel.Writer.TryComplete();
            _onDispose(this);
        }
    }
}
