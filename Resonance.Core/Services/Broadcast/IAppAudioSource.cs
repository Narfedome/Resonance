namespace Resonance.Services.Broadcast
{
    /// <summary>Son de Resonance, et de lui seul, capturé par la plateforme.</summary>
    public interface IAppAudioSource
    {
        /// <summary>Blocs de <see cref="AudioFramer.FrameBytes"/> octets. La capture dure le temps de la lecture ;
        /// une fin sans annulation veut dire que le système l'a interrompue.</summary>
        IAsyncEnumerable<byte[]> ReadFramesAsync(CancellationToken ct);
    }
}
