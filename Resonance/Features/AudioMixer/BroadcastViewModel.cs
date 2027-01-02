using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Resonance.Services;
using Resonance.Services.Broadcast;

namespace Resonance.Features.AudioMixer
{
    /// <summary>
    /// Bouton Discord du mixeur : du clic à la diffusion (code secret, connexion du bot, choix du salon), puis
    /// son arrêt. Seul abonné des événements de la session. Tout se passe sur le fil de l'écran.
    /// </summary>
    public partial class BroadcastViewModel : BaseViewModel
    {
        private readonly BroadcastSession _session;
        private readonly IVoiceLink _link;
        private readonly IBotSecretStore _secrets;

        // Non nul du clic de départ jusqu'à la diffusion, à l'échec ou à l'abandon.
        private CancellationTokenSource? _start;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateLabel))]
        private BroadcastState state;

        public BroadcastViewModel(BroadcastSession session, IVoiceLink link, IBotSecretStore secrets)
        {
            _session = session;
            _link = link;
            _secrets = secrets;

            // Ces événements arrivent d'un fil de travail.
            _session.StateChanged += _ => MainThread.BeginInvokeOnMainThread(RefreshState);
            _session.Failed += failure => MainThread.BeginInvokeOnMainThread(async () =>
                await UiErrors.RunAsync(() => ShowFailureAsync(MessageKeyOf(failure)), "BroadcastViewModel.Failed"));

            WeakReferenceMessenger.Default.Register<LanguageChangedMessage>(this, (r, m) =>
                ((BroadcastViewModel)r).OnPropertyChanged(nameof(StateLabel)));
        }

        /// <summary>État de la diffusion et effet du clic, pour l'infobulle et la lecture d'écran.</summary>
        public string StateLabel => Loc[State switch
        {
            BroadcastState.Connecting => "BroadcastStateConnecting",
            BroadcastState.Live => "BroadcastStateLive",
            _ => "BroadcastStateStopped",
        }];

        // Exécutions concurrentes permises : pendant la connexion, un second clic l'arrête.
        [RelayCommand(AllowConcurrentExecutions = true)]
        private Task ToggleAsync() => State == BroadcastState.Stopped ? StartAsync() : StopAsync();

        private async Task StartAsync()
        {
            using var start = new CancellationTokenSource();
            _start = start;
            RefreshState();

            string? failureKey = null;
            try
            {
                failureKey = await ConnectBotAsync(start.Token) ?? await JoinChannelAsync(start.Token);
            }
            catch (OperationCanceledException)
            {
                // Abandon : second clic sur le bouton, ou boîte de dialogue annulée.
            }
            finally
            {
                _start = null;
                RefreshState();
            }

            if (failureKey is not null)
                await ShowFailureAsync(failureKey);
        }

        private Task StopAsync()
        {
            _start?.Cancel();
            return _session.StopAsync();
        }

        /// <summary>La connexion du bot et le choix du salon précèdent la session : elle est encore arrêtée, mais
        /// l'utilisateur voit déjà une connexion.</summary>
        private void RefreshState()
        {
            // L'état est relu, pas pris dans l'événement : celui-ci peut arriver après un autre changement.
            var session = _session.State;
            State = session == BroadcastState.Stopped && _start is not null ? BroadcastState.Connecting : session;
        }

        /// <summary>Connecte le bot, en demandant son code s'il manque ou s'il est refusé. Rend la clé du message
        /// d'échec, ou null si le bot est connecté.</summary>
        private async Task<string?> ConnectBotAsync(CancellationToken ct)
        {
            var stored = await ReadSecretAsync();
            ct.ThrowIfCancellationRequested();
            var secret = stored ?? await AskSecretAsync();
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var outcome = await _link.LoginAsync(secret, ct);
                if (outcome == LoginOutcome.Accepted)
                {
                    // Même si l'arrêt vient d'être demandé : ce code est bon, inutile de le redemander.
                    if (secret != stored)
                        await SaveSecretAsync(secret);
                    return null;
                }

                // La liaison peut finir de se fermer, puis rendre son échec malgré un arrêt demandé entre-temps.
                ct.ThrowIfCancellationRequested();
                if (outcome == LoginOutcome.Unreachable) return "BroadcastUnreachable";

                await ShowFailureAsync("BroadcastBotRefused");
                ct.ThrowIfCancellationRequested();
                secret = await AskSecretAsync();
            }
        }

        /// <summary>Fait choisir un salon et y lance la diffusion. Rend la clé du message d'échec, ou null.</summary>
        private async Task<string?> JoinChannelAsync(CancellationToken ct)
        {
            IReadOnlyList<VoiceChannelRef> channels;
            try
            {
                channels = await _link.GetChannelsAsync(ct);
            }
            catch (Exception e)
            {
                ct.ThrowIfCancellationRequested();
                CrashLogger.LogException("BroadcastViewModel.GetChannelsAsync", e);
                return "BroadcastUnreachable";
            }
            ct.ThrowIfCancellationRequested();
            if (channels.Count == 0) return "BroadcastNoChannel";

            var index = await ShowActionSheetIndexAsync(
                Loc["BroadcastChooseChannel"], channels.Select(c => $"{c.GuildName} / {c.ChannelName}").ToArray());
            if (index < 0) throw new OperationCanceledException();
            ct.ThrowIfCancellationRequested();

            try
            {
                await _session.StartAsync(channels[index]);
                return null;
            }
            catch (Exception e)
            {
                CrashLogger.LogException("BroadcastViewModel.StartAsync", e);
                return "BroadcastJoinFailed";
            }
        }

        /// <summary>Un stockage illisible compte comme une absence de code.</summary>
        private async Task<BotSecret?> ReadSecretAsync()
        {
            try
            {
                var secret = await _secrets.ReadAsync();
                if (secret is not null)
                    SecretRedactor.Protect(secret);
                return secret;
            }
            catch (Exception e)
            {
                CrashLogger.LogException("BroadcastViewModel.ReadSecretAsync", e);
                return null;
            }
        }

        private async Task SaveSecretAsync(BotSecret secret)
        {
            try
            {
                await _secrets.SaveAsync(secret);
            }
            catch (Exception e)
            {
                CrashLogger.LogException("BroadcastViewModel.SaveSecretAsync", e);
                await ShowFailureAsync("BroadcastSecretNotSaved");
            }
        }

        /// <summary>Une boîte annulée ou validée vide abandonne le démarrage.</summary>
        private async Task<BotSecret> AskSecretAsync()
        {
            var secret = BotSecret.Parse(await ShowPromptAsync(
                Loc["BroadcastSecretTitle"], Loc["BroadcastSecretPrompt"], isPassword: true));
            if (secret is null) throw new OperationCanceledException();
            SecretRedactor.Protect(secret);
            return secret;
        }

        private static string MessageKeyOf(BroadcastFailure failure) => failure switch
        {
            BroadcastFailure.CaptureStopped => "BroadcastCaptureStopped",
            _ => "BroadcastConnectionLost",
        };

        private Task ShowFailureAsync(string messageKey)
        {
            CrashLogger.Log($"Diffusion Discord : {messageKey}");
            return ShowInfoAsync(Loc["ErrorTitle"], Loc[messageKey]);
        }
    }
}
