using System.Net;
using Discord;
using Discord.Audio;
using Discord.Net;
using Discord.WebSocket;
using Resonance.Services;
using Resonance.Services.Broadcast;

namespace Resonance.Platforms.Windows.Broadcast;

/// <summary>
/// Liaison du bot avec Discord par Discord.Net. Les reprises automatiques de Discord.Net dans le salon sont
/// désactivées : une coupure est signalée une fois, et la session décide de la suite.
/// </summary>
internal sealed class DiscordVoiceLink : IVoiceLink
{
    private const int AuthenticationFailedCloseCode = 4004;

    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ReadyPollInterval = TimeSpan.FromMilliseconds(100);

    private DiscordSocketClient? _client;
    private BotSecret? _secret;
    private VoiceConnection? _connection;
    private volatile SocketSelfUser? _readyUser;
    private volatile string? _lastLogged;
    private int _leavesInProgress;

    public event Action? Dropped;

    public async Task<LoginOutcome> LoginAsync(BotSecret secret, CancellationToken ct)
    {
        SecretRedactor.Protect(secret);

        if (_client is { ConnectionState: ConnectionState.Connected } && _secret?.Reveal() == secret.Reveal())
        {
            try
            {
                await WithinConnectTimeoutAsync(ReadyClientAsync, ct);
                return LoginOutcome.Accepted;
            }
            catch (TimeoutException e)
            {
                CrashLogger.LogException("DiscordVoiceLink.LoginAsync", e);
                await LogoutAsync();
                return LoginOutcome.Unreachable;
            }
            catch (InvalidOperationException)
            {
                // La connexion a coupé pendant l'attente : une nouvelle est ouverte ci-dessous.
            }
        }
        await LogoutAsync();

        try
        {
            // Discord.Net ne fait que journaliser un code mal formé, puis tente quand même la connexion.
            TokenUtils.ValidateToken(TokenType.Bot, secret.Reveal());
        }
        catch (ArgumentException)
        {
            return LoginOutcome.Refused;
        }

        _client = CreateClient();
        _secret = secret;
        LoginOutcome outcome;
        try
        {
            outcome = await ConnectAsync(_client, secret).WaitAsync(ConnectTimeout, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            await LogoutAsync();
            throw;
        }
        catch (Exception e)
        {
            CrashLogger.LogException("DiscordVoiceLink.LoginAsync", e);
            outcome = IsRefusal(e) ? LoginOutcome.Refused : LoginOutcome.Unreachable;
        }

        if (outcome != LoginOutcome.Accepted)
            await LogoutAsync();
        return outcome;
    }

    public async Task<IReadOnlyList<VoiceChannelRef>> GetChannelsAsync(CancellationToken ct)
    {
        var client = await WithinConnectTimeoutAsync(ReadyClientAsync, ct);
        return client.Guilds
            .OrderBy(guild => guild.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(guild => guild.Id)
            .SelectMany(guild => guild.VoiceChannels
                // Un salon de conférence est aussi un salon vocal pour Discord.Net.
                .Where(channel => channel is not SocketStageChannel)
                // Discord envoie aussi les salons interdits au bot. CurrentUser est nul un court instant quand un
                // serveur arrive en retard : Discord.Net range ses salons avant ses membres.
                .Where(channel => guild.CurrentUser?.GetPermissions(channel).ViewChannel == true)
                .OrderBy(channel => channel.Position)
                .Select(channel => new VoiceChannelRef(guild.Id, channel.Id, guild.Name, channel.Name)))
            .ToList();
    }

    public async Task JoinAsync(VoiceChannelRef channel, CancellationToken ct)
    {
        await LeaveAsync();
        try
        {
            await WithinConnectTimeoutAsync(async limit =>
            {
                var client = await ReadyClientAsync(limit);
                var target = client.GetGuild(channel.GuildId)?.GetVoiceChannel(channel.ChannelId)
                    ?? throw new InvalidOperationException("Le bot ne trouve pas ce salon.");
                var connection = new VoiceConnection(target, () => Dropped?.Invoke());
                _connection = connection;
                await connection.OpenAsync().WaitAsync(limit);
                return connection;
            }, ct);
        }
        catch
        {
            await LeaveAsync();
            throw;
        }
    }

    public ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken ct) =>
        _connection?.SendAsync(frame, ct) ?? throw new InvalidOperationException("Le bot n'est dans aucun salon.");

    public async Task LeaveAsync()
    {
        if (Interlocked.Exchange(ref _connection, null) is not { } connection) return;
        // Avant le délai maximal : même si Discord ne répond pas, plus aucune coupure ne sera signalée.
        connection.Release();
        await WithinCloseTimeoutAsync(nameof(LeaveAsync), async () =>
        {
            Interlocked.Increment(ref _leavesInProgress);
            try
            {
                await connection.CloseAsync();
            }
            finally
            {
                Interlocked.Decrement(ref _leavesInProgress);
            }
        });
    }

    public async Task LogoutAsync()
    {
        _secret = null;
        if (Interlocked.Exchange(ref _client, null) is not { } client) return;
        await WithinCloseTimeoutAsync(nameof(LogoutAsync), async () =>
        {
            await LeaveAsync();
            await client.StopAsync();
            await client.LogoutAsync();
            await client.DisposeAsync();
        });
    }

    /// <summary>Client connecté dont la liste des serveurs est complète. Lève une exception s'il n'est pas
    /// connecté, ou s'il se déconnecte pendant l'attente.</summary>
    private async Task<DiscordSocketClient> ReadyClientAsync(CancellationToken ct)
    {
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            if (_client is not { ConnectionState: ConnectionState.Connected } client)
                throw new InvalidOperationException("Le bot n'est pas connecté à Discord.");
            if (HasAllGuilds(client)) return client;
            // Pas d'événement à attendre : une session reprise n'émet pas Ready.
            await Task.Delay(ReadyPollInterval, ct);
        }
    }

    /// <summary>
    /// Après une reconnexion, Discord.Net est « connecté » avant d'avoir reçu les serveurs. Une nouvelle session
    /// crée un nouvel utilisateur courant, et Ready suit ; une session reprise garde l'utilisateur et les
    /// serveurs, sans Ready. Le second critère couvre une session coupée avant son Ready, puis reprise.
    /// </summary>
    private bool HasAllGuilds(DiscordSocketClient client) =>
        ReferenceEquals(client.CurrentUser, _readyUser) || client.Guilds.All(guild => guild.IsSynced);

    private DiscordSocketClient CreateClient()
    {
        var client = new DiscordSocketClient(new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.Guilds | GatewayIntents.GuildVoiceStates,
            EnableVoiceDaveEncryption = true,
            LogLevel = LogSeverity.Warning,
        });
        // LogoutAsync retire le client avant de l'arrêter.
        client.Log += message => Log(message, stopping: _client != client || Volatile.Read(ref _leavesInProgress) > 0);
        return client;
    }

    /// <summary>Accepté une fois la liste des serveurs reçue. Le premier échec est définitif, alors que
    /// Discord.Net réessaierait sans fin, même avec un code refusé.</summary>
    private async Task<LoginOutcome> ConnectAsync(DiscordSocketClient client, BotSecret secret)
    {
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var failed = new TaskCompletionSource<LoginOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Ready += () =>
        {
            _readyUser = client.CurrentUser;
            ready.TrySetResult();
            return Task.CompletedTask;
        };
        client.Connected += () =>
        {
            connected.TrySetResult();
            return Task.CompletedTask;
        };
        client.Disconnected += error =>
        {
            var refused = IsRefusal(error);
            failed.TrySetResult(refused ? LoginOutcome.Refused : LoginOutcome.Unreachable);
            // Aussi après la connexion : un code régénéré chez Discord ne sera plus jamais accepté.
            return refused ? client.StopAsync() : Task.CompletedTask;
        };

        await client.LoginAsync(TokenType.Bot, secret.Reveal(), validateToken: false);
        await client.StartAsync();

        // Les deux événements partent de fils différents, sans ordre garanti.
        var accepted = Task.WhenAll(ready.Task, connected.Task);
        return await Task.WhenAny(accepted, failed.Task) == accepted ? LoginOutcome.Accepted : await failed.Task;
    }

    private static bool IsRefusal(Exception? error)
    {
        for (; error is not null; error = error.InnerException)
        {
            if (error is HttpException { HttpCode: HttpStatusCode.Unauthorized }
                or WebSocketClosedException { CloseCode: AuthenticationFailedCloseCode })
                return true;
        }
        return false;
    }

    private Task Log(LogMessage message, bool stopping)
    {
        // Discord.Net journalise comme une erreur l'annulation que cause tout arrêt demandé.
        if (stopping && IsPlainCancellation(message.Exception)) return Task.CompletedTask;

        var text = $"Discord [{message.Source}] {message.Message} {message.Exception}";
        // Un bloc refusé par le chiffrement est signalé 50 fois par seconde : il chasserait le reste du journal.
        if (text != _lastLogged)
        {
            _lastLogged = text;
            CrashLogger.Log(text);
        }
        return Task.CompletedTask;
    }

    /// <summary>Une annulation qui vient d'un délai dépassé est une vraie erreur.</summary>
    private static bool IsPlainCancellation(Exception? error)
    {
        if (error is not OperationCanceledException) return false;
        for (var cause = error.InnerException; cause is not null; cause = cause.InnerException)
        {
            if (cause is TimeoutException) return false;
        }
        return true;
    }

    /// <summary>Un délai dépassé lève <see cref="TimeoutException"/>, pour le distinguer d'une annulation demandée.</summary>
    private static async Task<T> WithinConnectTimeoutAsync<T>(Func<CancellationToken, Task<T>> connect, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(ConnectTimeout);
        try
        {
            return await connect(limit.Token);
        }
        catch (OperationCanceledException e) when (limit.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            throw new TimeoutException("Discord n'a pas répondu à temps.", e);
        }
    }

    /// <summary>Une fermeture qui échoue ou qui traîne est journalisée et abandonnée : l'arrêt doit aboutir.</summary>
    private static async Task WithinCloseTimeoutAsync(string step, Func<Task> close)
    {
        try
        {
            await Task.Run(close).WaitAsync(CloseTimeout);
        }
        catch (Exception e)
        {
            CrashLogger.LogException($"DiscordVoiceLink.{step}", e);
        }
    }

    /// <summary>Un passage du bot dans un salon, de la connexion à la sortie.</summary>
    private sealed class VoiceConnection(SocketVoiceChannel channel, Action onDropped)
    {
        private const int Bitrate = 128 * 1024;
        private const int BufferMillis = 100;

        private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(5);

        private readonly object _gate = new();
        private Task _opening = Task.CompletedTask;
        private AudioOutStream? _output;
        private bool _released;
        private bool _disconnected;

        public Task OpenAsync() => _opening = ConnectAsync();

        private async Task ConnectAsync()
        {
            var audio = await channel.ConnectAsync(selfDeaf: true)
                ?? throw new InvalidOperationException("Discord n'a pas ouvert la liaison vocale.");
            audio.Disconnected += _ => OnDisconnectedAsync(audio);
            lock (_gate)
            {
                // La liaison a pu couper avant l'abonnement, ou la connexion être abandonnée entre-temps.
                if (_released || _disconnected || audio.ConnectionState != ConnectionState.Connected)
                    throw new InvalidOperationException("La liaison vocale a coupé pendant la connexion.");
                _output = audio.CreatePCMStream(AudioApplication.Music, Bitrate, BufferMillis);
            }
        }

        private async Task OnDisconnectedAsync(IAudioClient audio)
        {
            // Selon la cause, Discord.Net s'apprête à se reconnecter seul : StopAsync l'en empêche.
            await audio.StopAsync();
            // Sous le verrou : une fois Release terminé, aucune coupure ne peut plus partir.
            lock (_gate)
            {
                var wasLive = _output is not null && !_disconnected;
                _disconnected = true;
                if (wasLive) onDropped();
            }
        }

        public async ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken ct)
        {
            // L'envoi de Discord.Net peut mourir sans prévenir : sa file reste alors pleine, et la diffusion
            // serait muette. Une attente trop longue compte comme une coupure.
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(SendTimeout);
            ValueTask writing;
            // Le bloc est encodé avant la première attente : le verrou empêche de libérer l'encodeur natif pendant ce temps.
            lock (_gate)
            {
                if (_output is null) throw new InvalidOperationException("Le salon est quitté.");
                writing = _output.WriteAsync(frame, limit.Token);
            }
            await writing;
        }

        /// <summary>Libère le flux et ne signale plus de coupure. Sans attente.</summary>
        public void Release()
        {
            lock (_gate)
            {
                _released = true;
                _output?.Dispose();
                _output = null;
            }
        }

        /// <summary>Sort du salon, ou abandonne la connexion en cours.</summary>
        public async Task CloseAsync()
        {
            if (channel.Guild.AudioClient is { } audio)
                await StopAndWaitAsync(audio);
            await channel.DisconnectAsync();
            try
            {
                // Sa propre fermeture, en cas d'échec, couperait la connexion suivante au même serveur.
                await _opening;
            }
            catch
            {
                // JoinAsync a déjà rendu cette erreur.
            }
        }

        /// <summary>Attend la fin réelle : le dernier événement d'une ancienne liaison efface celle du serveur
        /// dans Discord.Net, même si elle a été remplacée depuis.</summary>
        private static async Task StopAndWaitAsync(IAudioClient audio)
        {
            var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            audio.Disconnected += _ =>
            {
                stopped.TrySetResult();
                return Task.CompletedTask;
            };
            var running = audio.ConnectionState != ConnectionState.Disconnected;
            await audio.StopAsync();
            if (running) await stopped.Task;
        }
    }
}
