using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Threading.Channels;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using Resonance.Services.Broadcast;

namespace Resonance.Platforms.Windows.Broadcast;

/// <summary>
/// Son que Resonance envoie à Windows, et lui seul, récupéré par la capture par processus. Le son continue
/// de sortir sur l'appareil.
/// </summary>
internal sealed class ProcessAudioSource : IAppAudioSource
{
    // File courte : si l'envoi prend du retard, le plus ancien est jeté plutôt que d'accumuler du délai.
    private const int QueuedFrames = 10;

    private static readonly WaveFormat Format = new(48_000, 16, 2);

    /// <summary>La capture par processus existe depuis Windows 10 2004, alors que l'appli se lance dès la 1809.</summary>
    [SupportedOSPlatformGuard("windows10.0.19041")]
    public static bool IsSupported => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041);

    public async IAsyncEnumerable<byte[]> ReadFramesAsync([EnumeratorCancellation] CancellationToken ct)
    {
        if (!IsSupported)
            throw new PlatformNotSupportedException();

        var frames = Channel.CreateBounded<byte[]>(
            new BoundedChannelOptions(QueuedFrames) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });
        var framer = new AudioFramer();

        await using var recorder = await new WasapiRecorderBuilder()
            .WithProcessLoopback((uint)Environment.ProcessId, ProcessLoopbackMode.IncludeTargetProcessTree)
            .WithFormat(Format)
            .BuildAsync();
        recorder.DataAvailable += (data, _, _, _) => framer.Push(data, frame => frames.Writer.TryWrite(frame));
        // Une capture interrompue termine la lecture, avec son erreur s'il y en a une.
        recorder.RecordingStopped += (_, e) => frames.Writer.TryComplete(e.Exception);
        recorder.StartRecording();

        await foreach (var frame in frames.Reader.ReadAllAsync(ct))
            yield return frame;
    }
}
