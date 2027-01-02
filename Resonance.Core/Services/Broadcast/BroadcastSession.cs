namespace Resonance.Services.Broadcast
{
    public enum BroadcastState { Stopped, Connecting, Live }

    public enum BroadcastFailure { ConnectionLost, CaptureStopped }

    /// <summary>
    /// Une diffusion dans un salon : la connexion, l'envoi du son, puis l'arrêt, demandé ou subi. Appelable
    /// depuis n'importe quel fil ; les événements partent du fil de travail, pas de celui de l'appelant.
    /// </summary>
    public sealed class BroadcastSession
    {
        private readonly IVoiceLink _link;
        private readonly IAppAudioSource _source;
        private readonly Action<string, Exception>? _logError;
        private readonly object _lock = new();
        private volatile BroadcastState _state;
        private volatile Run? _run;

        /// <param name="logError">Reçoit l'étape et l'erreur de chaque panne que la session absorbe : ses appelants
        /// n'en voient que le résultat.</param>
        public BroadcastSession(IVoiceLink link, IAppAudioSource source, Action<string, Exception>? logError = null)
        {
            _link = link;
            _source = source;
            _logError = logError;
            _link.Dropped += () => OnConnectionLost(_run);
        }

        public event Action<BroadcastState>? StateChanged;
        public event Action<BroadcastFailure>? Failed;

        public BroadcastState State => _state;

        /// <summary>Rend la main une fois en diffusion. Sans effet si la session n'est pas arrêtée. Une connexion
        /// qui échoue lève son exception ici, une fois la session revenue à l'arrêt.</summary>
        public Task StartAsync(VoiceChannelRef channel)
        {
            lock (_lock)
            {
                if (_run is not null) return Task.CompletedTask;

                _state = BroadcastState.Connecting;
                var run = new Run();
                _run = run;
                // Task.Run : ni la connexion ni l'envoi ne doivent occuper le fil de l'écran.
                run.Completion = Task.Run(() => RunAsync(run, channel));
                return run.Started.Task;
            }
        }

        /// <summary>Rend la main une fois le salon quitté. Sans effet si la session est arrêtée.</summary>
        public async Task StopAsync()
        {
            Run run;
            lock (_lock)
            {
                if (_run is null) return;
                run = _run;
                run.StopRequested = true;
            }
            await run.Stop.CancelAsync().ConfigureAwait(false);
            await run.Completion.ConfigureAwait(false);
        }

        private async Task RunAsync(Run run, VoiceChannelRef channel)
        {
            Notify(StateChanged, BroadcastState.Connecting);

            BroadcastFailure? failure = null;
            Exception? joinError = null;
            try
            {
                await _link.JoinAsync(channel, run.Stop.Token);
            }
            catch (Exception e)
            {
                joinError = e;
            }

            if (joinError is null && TryGoLive(run))
            {
                Notify(StateChanged, BroadcastState.Live);
                run.Started.SetResult();
                failure = await PumpAsync(run);
            }

            try
            {
                await _link.LeaveAsync();
            }
            catch (Exception e)
            {
                // Le salon est perdu de toute façon, et l'arrêt doit aboutir.
                LogError("sortie du salon", e);
            }

            lock (_lock)
            {
                // Un arrêt demandé, même pendant la sortie du salon, prime sur la panne.
                if (run.StopRequested)
                {
                    failure = null;
                    joinError = null;
                }
                _state = BroadcastState.Stopped;
                _run = null;
            }
            Notify(StateChanged, BroadcastState.Stopped);

            if (joinError is not null)
                run.Started.SetException(joinError);
            else
                run.Started.TrySetResult();

            if (failure is { } reported)
                Notify(Failed, reported);
        }

        /// <summary>Un abonné qui lève une exception ne change pas le déroulement de la session.</summary>
        private void Notify<T>(Action<T>? subscribers, T value)
        {
            try
            {
                subscribers?.Invoke(value);
            }
            catch (Exception e)
            {
                // L'erreur est celle de l'abonné : la diffusion et l'arrêt doivent aboutir.
                LogError("abonné", e);
            }
        }

        private bool TryGoLive(Run run)
        {
            lock (_lock)
            {
                // La connexion a pu aboutir malgré l'annulation.
                if (run.StopRequested) return false;
                _state = BroadcastState.Live;
                return true;
            }
        }

        /// <summary>Seul endroit où une coupure est traitée, que la liaison la signale ou qu'un envoi échoue.
        /// Sans effet sans diffusion en cours.</summary>
        private static void OnConnectionLost(Run? run)
        {
            if (run is null) return;
            run.ConnectionLost = true;
            // CancelAsync : la suite de l'arrêt ne doit pas se dérouler sur le fil de la liaison.
            _ = run.Sending.CancelAsync();
        }

        private async Task<BroadcastFailure> PumpAsync(Run run)
        {
            try
            {
                await foreach (var frame in _source.ReadFramesAsync(run.Sending.Token))
                {
                    try
                    {
                        await _link.SendAsync(frame, run.Sending.Token);
                    }
                    catch (Exception e)
                    {
                        // Avant OnConnectionLost, qui annule lui-même l'envoi.
                        LogUnlessCancelled("envoi", e, run);
                        OnConnectionLost(run);
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                LogUnlessCancelled("capture", e, run);
            }
            return run.ConnectionLost ? BroadcastFailure.ConnectionLost : BroadcastFailure.CaptureStopped;
        }

        /// <summary>L'annulation par un arrêt demandé ou par une coupure déjà signalée n'est pas une panne.</summary>
        private void LogUnlessCancelled(string step, Exception error, Run run)
        {
            if (error is OperationCanceledException && run.Sending.IsCancellationRequested) return;
            LogError(step, error);
        }

        private void LogError(string step, Exception error) => _logError?.Invoke($"BroadcastSession.{step}", error);

        /// <summary>Une diffusion, du démarrage à l'arrêt.</summary>
        private sealed class Run
        {
            private volatile bool _connectionLost;

            public Run() => Sending = CancellationTokenSource.CreateLinkedTokenSource(Stop.Token);

            // Jamais libérés : un arrêt ou une coupure peut les annuler alors que la diffusion vient de finir.
            public CancellationTokenSource Stop { get; } = new();

            /// <summary>Lecture de la source et envoi : annulés par l'arrêt ou par une coupure.</summary>
            public CancellationTokenSource Sending { get; }

            /// <summary>Fini quand la connexion a abouti, échoué ou été abandonnée.</summary>
            public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public Task Completion { get; set; } = Task.CompletedTask;

            /// <summary>Écrit sous le verrou de la session.</summary>
            public bool StopRequested { get; set; }

            public bool ConnectionLost
            {
                get => _connectionLost;
                set => _connectionLost = value;
            }
        }
    }
}
