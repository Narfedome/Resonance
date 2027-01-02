namespace Resonance.Services.Broadcast
{
    public enum LoginOutcome { Accepted, Refused, Unreachable }

    /// <summary>Liaison du bot avec Discord, implémentée par plateforme.</summary>
    public interface IVoiceLink
    {
        /// <summary>La connexion au salon a coupé, sans que <see cref="LeaveAsync"/> l'ait demandé. Une tentative de
        /// <see cref="JoinAsync"/> qui échoue lève une exception à la place. Peut partir de n'importe quel fil.
        /// Aucun ne part de l'ancienne connexion une fois <see cref="LeaveAsync"/> terminé : il arrêterait la
        /// diffusion suivante.</summary>
        event Action? Dropped;

        Task<LoginOutcome> LoginAsync(BotSecret secret, CancellationToken ct);

        Task<IReadOnlyList<VoiceChannelRef>> GetChannelsAsync(CancellationToken ct);

        Task JoinAsync(VoiceChannelRef channel, CancellationToken ct);

        /// <summary>Envoie un bloc de <see cref="AudioFramer.FrameBytes"/> octets.</summary>
        ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken ct);

        /// <summary>Quitte le salon. Appelable aussi après un <see cref="JoinAsync"/> échoué ou annulé.</summary>
        Task LeaveAsync();

        Task LogoutAsync();
    }
}
