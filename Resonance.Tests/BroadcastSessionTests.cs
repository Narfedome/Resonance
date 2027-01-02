using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Resonance.Services.Broadcast;

namespace Resonance.Tests;

public class BroadcastSessionTests
{
    private static readonly VoiceChannelRef Tavern = new(1, 2, "La table", "Taverne");

    private readonly FakeVoiceLink _link = new();
    private readonly FakeAudioSource _source = new();
    private readonly ConcurrentQueue<BroadcastState> _states = new();
    private readonly ConcurrentQueue<BroadcastFailure> _failures = new();
    private readonly ConcurrentQueue<string> _logged = new();
    private readonly SemaphoreSlim _failed = new(0);
    private readonly BroadcastSession _session;
    private BroadcastState _stateOnFailure = BroadcastState.Live;

    public BroadcastSessionTests()
    {
        _session = new BroadcastSession(_link, _source, (_, error) => _logged.Enqueue(error.Message));
        _session.StateChanged += _states.Enqueue;
        _session.Failed += failure =>
        {
            _failures.Enqueue(failure);
            _stateOnFailure = _session.State;
            _failed.Release();
        };
    }

    [Fact]
    public async Task Start_GoesThroughConnectingThenLive()
    {
        await _session.StartAsync(Tavern).Soon();

        Assert.Equal([BroadcastState.Connecting, BroadcastState.Live], _states);
        Assert.Equal(BroadcastState.Live, _session.State);
        Assert.Equal(Tavern, _link.Joined);
    }

    [Fact]
    public async Task Live_SendsEveryFrameInOrder()
    {
        await _session.StartAsync(Tavern).Soon();

        _source.Push([1]);
        _source.Push([2]);
        _source.Push([3]);

        Assert.Equal([1], await _link.NextSentAsync());
        Assert.Equal([2], await _link.NextSentAsync());
        Assert.Equal([3], await _link.NextSentAsync());
    }

    [Fact]
    public async Task Start_Twice_JoinsOnce()
    {
        var joining = new TaskCompletionSource();
        _link.OnJoin = _ => joining.Task;

        var first = _session.StartAsync(Tavern);
        var second = _session.StartAsync(Tavern);
        await second.Soon();
        joining.SetResult();
        await first.Soon();

        Assert.Equal(1, _link.JoinCount);
        Assert.Equal([BroadcastState.Connecting, BroadcastState.Live], _states);
    }

    [Fact]
    public async Task Start_WhenJoinFails_ReturnsToStopped()
    {
        // StartAsync rend l'erreur avant la fin du travail de la session. La valeur posée pendant la sortie du
        // salon disparaît du fil de travail quand ce travail rend la main : plus rien ne peut être notifié.
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var running = new AsyncLocal<bool>(change =>
        {
            if (change.PreviousValue && !change.CurrentValue) ended.TrySetResult();
        });
        _link.OnLeave = () =>
        {
            running.Value = true;
            return Task.CompletedTask;
        };
        _link.OnJoin = _ => throw new InvalidOperationException("salon plein");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => _session.StartAsync(Tavern).Soon());
        await ended.Task.Soon();

        Assert.Equal("salon plein", error.Message);
        Assert.Equal(BroadcastState.Stopped, _session.State);
        Assert.Equal([BroadcastState.Connecting, BroadcastState.Stopped], _states);
        Assert.Equal(1, _link.LeaveCount);
        Assert.Empty(_failures);
    }

    [Fact]
    public async Task Stop_WhileConnecting_NeverGoesLive()
    {
        _link.OnJoin = ct => Task.Delay(Timeout.Infinite, ct);

        var start = _session.StartAsync(Tavern);
        await _session.StopAsync().Soon();
        await start.Soon();

        Assert.Equal([BroadcastState.Connecting, BroadcastState.Stopped], _states);
        Assert.Equal(1, _link.LeaveCount);
        Assert.Empty(_failures);
    }

    [Fact]
    public async Task Stop_WhileConnecting_WhenTheJoinSucceedsAnyway_NeverGoesLive()
    {
        var joining = new TaskCompletionSource();
        _link.OnJoin = _ => joining.Task;

        var start = _session.StartAsync(Tavern);
        var stop = _session.StopAsync();
        joining.SetResult();
        await stop.Soon();
        await start.Soon();

        Assert.Equal([BroadcastState.Connecting, BroadcastState.Stopped], _states);
        Assert.Equal(1, _link.LeaveCount);
    }

    [Fact]
    public async Task Stop_WhenLive_WaitsForTheChannelToBeLeft()
    {
        var leaving = new TaskCompletionSource();
        var left = new TaskCompletionSource();
        _link.OnLeave = () =>
        {
            leaving.SetResult();
            return left.Task;
        };
        await _session.StartAsync(Tavern).Soon();
        _source.Push([1]);
        await _link.NextSentAsync();

        var stop = _session.StopAsync();
        await leaving.Task.Soon();
        Assert.False(stop.IsCompleted);
        Assert.False(_source.IsReading);
        left.SetResult();
        await stop.Soon();

        Assert.Equal([BroadcastState.Connecting, BroadcastState.Live, BroadcastState.Stopped], _states);
        Assert.Equal(1, _link.LeaveCount);
        Assert.Empty(_failures);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CaptureEnds_StopsAndReports(bool withError)
    {
        await _session.StartAsync(Tavern).Soon();

        _source.End(withError ? new InvalidOperationException("périphérique retiré") : null);
        await _failed.WaitAsync().Soon();

        Assert.Equal([BroadcastFailure.CaptureStopped], _failures);
        Assert.Equal(BroadcastState.Stopped, _stateOnFailure);
        Assert.Equal([BroadcastState.Connecting, BroadcastState.Live, BroadcastState.Stopped], _states);
        Assert.Equal(1, _link.LeaveCount);
    }

    [Fact]
    public async Task Dropped_StopsAndReports()
    {
        await _session.StartAsync(Tavern).Soon();

        _link.Drop();
        _link.Drop();
        await _failed.WaitAsync().Soon();

        Assert.Equal([BroadcastFailure.ConnectionLost], _failures);
        Assert.Equal(BroadcastState.Stopped, _stateOnFailure);
        Assert.Equal(1, _link.LeaveCount);
        Assert.False(_source.IsReading);
    }

    [Fact]
    public async Task SendFails_CountsAsALostConnection()
    {
        _link.OnSend = _ => throw new IOException("flux fermé");
        await _session.StartAsync(Tavern).Soon();

        _source.Push([1]);
        await _failed.WaitAsync().Soon();

        Assert.Equal([BroadcastFailure.ConnectionLost], _failures);
        Assert.Equal(BroadcastState.Stopped, _stateOnFailure);
        Assert.Equal(1, _link.LeaveCount);
        Assert.False(_source.IsReading);
    }

    [Fact]
    public async Task LeaveFails_StillStops()
    {
        _link.OnLeave = () => throw new IOException("déjà déconnecté");
        await _session.StartAsync(Tavern).Soon();

        await _session.StopAsync().Soon();

        Assert.Equal(BroadcastState.Stopped, _session.State);
        Assert.Equal([BroadcastState.Connecting, BroadcastState.Live, BroadcastState.Stopped], _states);
        Assert.Empty(_failures);
    }

    [Fact]
    public async Task Stop_WhenStopped_DoesNothing()
    {
        await _session.StopAsync().Soon();

        Assert.Empty(_states);
        Assert.Equal(0, _link.LeaveCount);
    }

    [Fact]
    public async Task Stop_WhileAFailureIsBeingHandled_ReportsNothing()
    {
        var leaving = new TaskCompletionSource();
        var left = new TaskCompletionSource();
        _link.OnLeave = () =>
        {
            leaving.SetResult();
            return left.Task;
        };
        await _session.StartAsync(Tavern).Soon();
        _link.Drop();
        await leaving.Task.Soon();

        var stop = _session.StopAsync();
        left.SetResult();
        await stop.Soon();

        Assert.Equal(BroadcastState.Stopped, _session.State);
        Assert.Empty(_failures);
    }

    [Fact]
    public async Task Dropped_RightAfterTheJoin_IsNotMissed()
    {
        _link.OnJoin = _ =>
        {
            _link.Drop();
            return Task.CompletedTask;
        };

        await _session.StartAsync(Tavern).Soon();
        await _failed.WaitAsync().Soon();

        Assert.Equal([BroadcastFailure.ConnectionLost], _failures);
        Assert.Equal(BroadcastState.Stopped, _stateOnFailure);
    }

    [Fact]
    public async Task Dropped_AfterTheStop_IsIgnored_AndTheNextStartWorks()
    {
        await _session.StartAsync(Tavern).Soon();
        await _session.StopAsync().Soon();

        _link.Drop();
        await AssertBroadcastsAgainAsync();

        Assert.Empty(_failures);
    }

    [Fact]
    public async Task Start_WorksAgain_AfterAFailedJoin()
    {
        _link.OnJoin = _ => throw new InvalidOperationException("salon plein");
        await Assert.ThrowsAsync<InvalidOperationException>(() => _session.StartAsync(Tavern).Soon());
        _link.OnJoin = _ => Task.CompletedTask;

        await AssertBroadcastsAgainAsync();
    }

    [Fact]
    public async Task Start_WorksAgain_AfterALostConnection()
    {
        await _session.StartAsync(Tavern).Soon();
        _link.Drop();
        await _failed.WaitAsync().Soon();

        await AssertBroadcastsAgainAsync();

        Assert.Equal([BroadcastFailure.ConnectionLost], _failures);
    }

    [Fact]
    public async Task CaptureFails_LogsTheCause()
    {
        await _session.StartAsync(Tavern).Soon();

        _source.End(new InvalidOperationException("périphérique retiré"));
        await _failed.WaitAsync().Soon();

        Assert.Equal(["périphérique retiré"], _logged);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StopOrDrop_LogsNoCancellation(bool dropped)
    {
        // L'envoi en cours est annulé lui aussi, comme celui d'une vraie liaison.
        var sending = new TaskCompletionSource();
        _link.OnSend = ct =>
        {
            sending.SetResult();
            return Task.Delay(Timeout.Infinite, ct);
        };
        await _session.StartAsync(Tavern).Soon();
        _source.Push([1]);
        await sending.Task.Soon();

        await StopOrDropAsync(dropped);

        Assert.Empty(_logged);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StopOrDrop_WhileWaitingForSound_LogsNoCancellation(bool dropped)
    {
        await _session.StartAsync(Tavern).Soon();
        _source.Push([1]);
        await _link.NextSentAsync();

        await StopOrDropAsync(dropped);

        Assert.Empty(_logged);
    }

    [Fact]
    public async Task SendFails_LogsTheCause()
    {
        // Un envoi trop long est annulé par la liaison elle-même : c'est une panne, pas un arrêt demandé.
        _link.OnSend = _ => throw new OperationCanceledException("envoi trop long");
        await _session.StartAsync(Tavern).Soon();

        _source.Push([1]);
        await _failed.WaitAsync().Soon();

        Assert.Equal(["envoi trop long"], _logged);
    }

    [Fact]
    public async Task LeaveFails_LogsTheCause()
    {
        _link.OnLeave = () => throw new IOException("déjà déconnecté");
        await _session.StartAsync(Tavern).Soon();

        await _session.StopAsync().Soon();

        Assert.Equal(["déjà déconnecté"], _logged);
    }

    [Fact]
    public async Task SubscriberThatThrows_IsLogged()
    {
        _session.StateChanged += state => throw new InvalidOperationException($"abonné en panne : {state}");

        await _session.StartAsync(Tavern).Soon();

        Assert.Equal(["abonné en panne : Connecting", "abonné en panne : Live"], _logged);
    }

    /// <summary>Coupe la liaison et attend la panne, ou arrête la session.</summary>
    private async Task StopOrDropAsync(bool dropped)
    {
        if (dropped)
        {
            _link.Drop();
            await _failed.WaitAsync().Soon();
        }
        else
        {
            await _session.StopAsync().Soon();
        }
    }

    private async Task AssertBroadcastsAgainAsync()
    {
        await _session.StartAsync(Tavern).Soon();
        _source.Push([7]);
        Assert.Equal([7], await _link.NextSentAsync());
        Assert.Equal(BroadcastState.Live, _session.State);

        await _session.StopAsync().Soon();
        Assert.Equal(BroadcastState.Stopped, _session.State);
    }

    [Fact]
    public async Task Start_ReadsTheSourceOnlyOnceTheChannelIsJoined()
    {
        var joinCalled = new TaskCompletionSource();
        var joining = new TaskCompletionSource();
        _link.OnJoin = _ =>
        {
            joinCalled.SetResult();
            return joining.Task;
        };
        VoiceChannelRef? joinedWhenReadingStarts = null;
        _source.OnRead = () => joinedWhenReadingStarts = _link.Joined;

        var start = _session.StartAsync(Tavern);
        await joinCalled.Task.Soon();
        Assert.False(_source.IsReading);
        joining.SetResult();
        await start.Soon();
        _source.Push([1]);
        await _link.NextSentAsync();

        Assert.Equal(Tavern, joinedWhenReadingStarts);
    }

    [Fact]
    public async Task SubscriberThatThrows_DoesNotDisturbTheSession()
    {
        _session.StateChanged += state => throw new InvalidOperationException($"abonné en panne : {state}");
        _session.Failed += failure => throw new InvalidOperationException($"abonné en panne : {failure}");

        await _session.StartAsync(Tavern).Soon();
        Assert.Equal(BroadcastState.Live, _session.State);
        _link.Drop();
        await _failed.WaitAsync().Soon();
        Assert.Equal(BroadcastState.Stopped, _stateOnFailure);
        Assert.Equal(1, _link.LeaveCount);

        await AssertBroadcastsAgainAsync();
        Assert.Equal(2, _link.LeaveCount);
        Assert.Equal(
            [
                BroadcastState.Connecting, BroadcastState.Live, BroadcastState.Stopped,
                BroadcastState.Connecting, BroadcastState.Live, BroadcastState.Stopped
            ],
            _states);
    }
}

/// <summary>Liaison factice. <see cref="OnJoin"/>, <see cref="OnSend"/> et <see cref="OnLeave"/> remplacent une
/// réponse immédiate par une attente ou une panne.</summary>
internal sealed class FakeVoiceLink : IVoiceLink
{
    private readonly Channel<byte[]> _sent = Channel.CreateUnbounded<byte[]>();
    private int _joinCount;
    private int _leaveCount;

    public event Action? Dropped;

    public Func<CancellationToken, Task> OnJoin { get; set; } = _ => Task.CompletedTask;
    public Func<CancellationToken, Task> OnSend { get; set; } = _ => Task.CompletedTask;
    public Func<Task> OnLeave { get; set; } = () => Task.CompletedTask;

    public VoiceChannelRef? Joined { get; private set; }
    public int JoinCount => _joinCount;
    public int LeaveCount => _leaveCount;

    public void Drop() => Dropped?.Invoke();

    public Task<byte[]> NextSentAsync() => _sent.Reader.ReadAsync().AsTask().Soon();

    public async Task JoinAsync(VoiceChannelRef channel, CancellationToken ct)
    {
        Interlocked.Increment(ref _joinCount);
        await OnJoin(ct);
        Joined = channel;
    }

    public async ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken ct)
    {
        await OnSend(ct);
        _sent.Writer.TryWrite(frame.ToArray());
    }

    public Task LeaveAsync()
    {
        Interlocked.Increment(ref _leaveCount);
        return OnLeave();
    }

    public Task<LoginOutcome> LoginAsync(BotSecret secret, CancellationToken ct) => throw new NotSupportedException();
    public Task<IReadOnlyList<VoiceChannelRef>> GetChannelsAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task LogoutAsync() => throw new NotSupportedException();
}

/// <summary>Source factice : chaque lecture repart d'une capture neuve, comme celle d'une plateforme.</summary>
internal sealed class FakeAudioSource : IAppAudioSource
{
    private Channel<byte[]> _capture = Channel.CreateUnbounded<byte[]>();

    public bool IsReading { get; private set; }

    /// <summary>Appelé au début de chaque lecture.</summary>
    public Action OnRead { get; set; } = () => { };

    public void Push(byte[] frame) => _capture.Writer.TryWrite(frame);

    public void End(Exception? error = null) => _capture.Writer.TryComplete(error);

    public async IAsyncEnumerable<byte[]> ReadFramesAsync([EnumeratorCancellation] CancellationToken ct)
    {
        IsReading = true;
        OnRead();
        try
        {
            await foreach (var frame in _capture.Reader.ReadAllAsync(ct))
                yield return frame;
        }
        finally
        {
            _capture = Channel.CreateUnbounded<byte[]>();
            IsReading = false;
        }
    }
}

internal static class Waiting
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    /// <summary>Attend un signal, et échoue au bout du délai au lieu de bloquer la suite des tests.</summary>
    public static Task Soon(this Task task) => task.WaitAsync(Limit);

    public static Task<T> Soon<T>(this Task<T> task) => task.WaitAsync(Limit);
}
