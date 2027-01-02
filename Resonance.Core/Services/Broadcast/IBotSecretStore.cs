namespace Resonance.Services.Broadcast
{
    /// <summary>Stockage protégé du code secret du bot. Chaque méthode lève une exception si le stockage est
    /// inutilisable.</summary>
    public interface IBotSecretStore
    {
        /// <summary>Null si aucun code n'est enregistré.</summary>
        Task<BotSecret?> ReadAsync();

        Task SaveAsync(BotSecret secret);

        Task DeleteAsync();
    }
}
