namespace Resonance.Services.Broadcast
{
    /// <summary>Salon vocal d'un serveur Discord, avec les noms à montrer.</summary>
    public sealed record VoiceChannelRef(ulong GuildId, ulong ChannelId, string GuildName, string ChannelName);
}
