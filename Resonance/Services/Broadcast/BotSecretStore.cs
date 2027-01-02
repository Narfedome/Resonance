namespace Resonance.Services.Broadcast;

/// <summary>Code secret du bot dans le stockage sécurisé du système, et nulle part ailleurs.</summary>
public sealed class BotSecretStore : IBotSecretStore
{
    private const string Key = "discord_bot_secret";

    public async Task<BotSecret?> ReadAsync() => BotSecret.Parse(await SecureStorage.Default.GetAsync(Key));

    public Task SaveAsync(BotSecret secret) => SecureStorage.Default.SetAsync(Key, secret.Reveal());

    public Task DeleteAsync()
    {
        SecureStorage.Default.Remove(Key);
        return Task.CompletedTask;
    }
}
