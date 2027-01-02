using Resonance.Services.Broadcast;

namespace Resonance.Tests;

public class BroadcastAudioTests
{
    [Fact]
    public void Push_KeepsTheRemainder()
    {
        var sound = Sound(7_680);
        var framer = new AudioFramer();
        var frames = new List<byte[]>();

        framer.Push(sound.AsSpan(0, 5_000), frames.Add);
        Assert.Single(frames);

        framer.Push(sound.AsSpan(5_000, 2_680), frames.Add);
        Assert.Equal(2, frames.Count);
        Assert.All(frames, frame => Assert.Equal(3_840, frame.Length));
        Assert.Equal(sound, frames.SelectMany(frame => frame));
    }

    [Fact]
    public void Push_LargeBuffer_GivesSeveralFrames()
    {
        var sound = Sound(11_520);
        var framer = new AudioFramer();
        var frames = new List<byte[]>();

        framer.Push([], frames.Add);
        Assert.Empty(frames);

        framer.Push(sound, frames.Add);
        Assert.Equal(3, frames.Count);
        Assert.All(frames, frame => Assert.Equal(3_840, frame.Length));
        Assert.Equal(sound, frames.SelectMany(frame => frame));
    }

    // 251 est premier : deux blocs voisins n'ont jamais le même contenu.
    private static byte[] Sound(int length) =>
        Enumerable.Range(0, length).Select(i => (byte)(i % 251)).ToArray();
}
