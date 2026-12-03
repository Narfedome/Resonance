using Resonance.Components;
using Plugin.Maui.Audio;

namespace Resonance.Tests;

public class ChannelStripViewModelTests : IDisposable
{
    private readonly TimeSpan _originalDuration;
    private readonly int _originalSteps;

    // Les paliers des fondus ne dépendent pas du temps réel, mais de cette attente factice : un
    // fondu va au bout sans rendre la main, sauf aux attentes que le test met en pause.
    private readonly FakeFadeDelay _fadeDelay = new();

    public ChannelStripViewModelTests()
    {
        // Fades réduits pour les tests (60 ms / 3 pas au lieu de 1,5 s / 30 pas).
        _originalDuration = ChannelStripViewModel.FadeDuration;
        _originalSteps = ChannelStripViewModel.FadeSteps;
        ChannelStripViewModel.FadeDuration = TimeSpan.FromMilliseconds(60);
        ChannelStripViewModel.FadeSteps = 3;
    }

    public void Dispose()
    {
        ChannelStripViewModel.FadeDuration = _originalDuration;
        ChannelStripViewModel.FadeSteps = _originalSteps;
    }

    private (ChannelStripViewModel vm, FakeAudioPlayer player) MakeStrip(double volume = 0.8)
    {
        var player = new FakeAudioPlayer();
        var vm = new ChannelStripViewModel { Volume = volume, Player = player, FadeDelay = _fadeDelay.Delay };
        return (vm, player);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
        while (!condition() && DateTime.UtcNow < deadline)
            await Task.Delay(10);
        Assert.True(condition());
    }

    [Fact]
    public void Play_WithoutFadeIn_PlaysAtTargetVolume()
    {
        var (vm, player) = MakeStrip(volume: 0.8);

        vm.Play();

        Assert.True(vm.IsPlaying);
        Assert.True(player.IsPlaying);
        Assert.Equal(0.8, player.Volume);
    }

    [Fact]
    public async Task Play_WithFadeIn_StartsSilent_ThenReachesTargetVolume()
    {
        var (vm, player) = MakeStrip(volume: 0.8);
        vm.IsFadeIn = true;
        var pause = _fadeDelay.PauseAtWait(1);

        vm.Play();

        // La lecture démarre immédiatement, mais à volume nul.
        Assert.True(vm.IsPlaying);
        Assert.True(player.IsPlaying);
        Assert.Equal(0, player.Volume);

        pause.Resume();
        await WaitUntilAsync(() => Math.Abs(player.Volume - 0.8) < 0.001);
    }

    [Fact]
    public async Task FadeOut_StopsPlayer_AndRestoresVolumeForNextPlay()
    {
        var (vm, player) = MakeStrip(volume: 0.6);
        vm.Play();

        await vm.FadeOut();

        Assert.False(vm.IsPlaying);
        Assert.Contains("Stop", player.Calls);
        Assert.Equal(0.6, player.Volume);
    }

    [Fact]
    public async Task StopPlayback_WithoutFadeOutSetting_StopsImmediately()
    {
        var (vm, player) = MakeStrip();
        vm.Play();
        player.Calls.Clear();

        await vm.StopPlayback();

        Assert.Equal(new[] { "Stop" }, player.Calls);
        Assert.False(vm.IsPlaying);
    }

    [Fact]
    public async Task StopPlayback_WithFadeOutSetting_FadesBeforeStopping()
    {
        var (vm, player) = MakeStrip(volume: 1.0);
        vm.IsFadeOut = true;
        vm.Play();
        player.VolumeHistory.Clear();

        await vm.StopPlayback();

        Assert.False(vm.IsPlaying);
        Assert.Contains("Stop", player.Calls);
        // Le volume est descendu par paliers avant l'arrêt (au moins un palier intermédiaire < 1).
        Assert.Contains(player.VolumeHistory, v => v < 1.0);
    }

    [Fact]
    public void PlaybackEnded_ResetsStripState_AndRewinds()
    {
        var (vm, player) = MakeStrip();
        vm.Play();

        player.RaisePlaybackEnded(stillPlaying: false);

        Assert.False(vm.IsPlaying);
        Assert.Equal(0, player.LastSeek);
    }

    [Fact]
    public void PlaybackEnded_WhileLooping_KeepsPlayingState()
    {
        var (vm, player) = MakeStrip();
        vm.IsLooping = true;
        vm.Play();

        // Certaines plateformes notifient la fin de chaque itération de boucle alors que la
        // lecture continue : l'état du strip ne doit pas être réinitialisé.
        player.RaisePlaybackEnded(stillPlaying: true);

        Assert.True(vm.IsPlaying);
        Assert.Null(player.LastSeek);
    }

    [Fact]
    public void TogglePlay_PausesWhenPlaying_AndResumes()
    {
        var (vm, player) = MakeStrip();

        vm.TogglePlay();
        Assert.True(vm.IsPlaying);

        vm.TogglePlay();
        Assert.False(vm.IsPlaying);
        Assert.Contains("Pause", player.Calls);
    }

    [Fact]
    public void VolumeAndLoopChanges_ApplyLiveToPlayer()
    {
        var (vm, player) = MakeStrip();

        vm.Volume = 0.25;
        vm.IsLooping = true;

        Assert.Equal(0.25, player.Volume);
        Assert.True(player.Loop);
    }

    [Fact]
    public void ReplacingPlayer_DetachesOldPlaybackEndedHandler()
    {
        var (vm, oldPlayer) = MakeStrip();
        vm.Play();

        vm.Player = new FakeAudioPlayer();

        // L'ancien player qui se termine ne doit plus toucher l'état du strip.
        vm.IsPlaying = true;
        oldPlayer.RaisePlaybackEnded(stillPlaying: false);
        Assert.True(vm.IsPlaying);
    }

    [Fact]
    public void ReplacingPlayer_DisposesOldPlayer()
    {
        var (vm, oldPlayer) = MakeStrip();

        vm.Player = new FakeAudioPlayer();

        // Un player remplacé ne sera plus jamais utilisé : sans Dispose, le FileStream sous-jacent
        // reste ouvert sur Windows et le MediaPlayer natif fuit sur Android.
        Assert.Contains("Dispose", oldPlayer.Calls);
    }

    [Fact]
    public void DisposePlayer_DisposesPlayer_AndResetsState()
    {
        var (vm, player) = MakeStrip();
        vm.Play();

        vm.DisposePlayer();

        Assert.Null(vm.Player);
        Assert.False(vm.IsPlaying);
        Assert.Contains("Dispose", player.Calls);
    }

    // --- Tests ajoutés pour les mutants survivants de Stryker (cf. Resonance.Tests/stryker-config.json) ---

    private static void AssertVolumes(IEnumerable<double> expected, IEnumerable<double> actual) =>
        Assert.Equal(expected.Select(v => Math.Round(v, 6)), actual.Select(v => Math.Round(v, 6)));

    [Fact]
    public void SettingSamePlayerAgain_KeepsIt()
    {
        var (vm, player) = MakeStrip();

        vm.Player = player;

        Assert.DoesNotContain("Dispose", player.Calls);
        Assert.True(player.HasPlaybackEndedSubscribers);
    }

    [Fact]
    public void ReplacingPlayer_UnsubscribesFromOldPlayer()
    {
        var (vm, oldPlayer) = MakeStrip();

        vm.Player = new FakeAudioPlayer();

        Assert.False(oldPlayer.HasPlaybackEndedSubscribers);
    }

    [Fact]
    public async Task ReplacingPlayer_CancelsRunningFade_SoTheNewPlayerIsNotStopped()
    {
        var (vm, oldPlayer) = MakeStrip();
        vm.Play();
        _fadeDelay.PauseAtWait(1);
        var fade = vm.FadeOut();

        var newPlayer = new FakeAudioPlayer();
        vm.Player = newPlayer;
        await fade;

        Assert.DoesNotContain("Stop", newPlayer.Calls);
    }

    [Fact]
    public void PlaybackEnded_DispatchedAfterPlayerWasReplaced_IsIgnored()
    {
        // Fin de lecture notifiée par l'ancien player, mais traitée par le dispatcher UI après son
        // remplacement : elle ne doit pas toucher au nouveau player ni à l'état du strip.
        var queued = new List<Action>();
        var originalDispatcher = ChannelStripViewModel.UiDispatcher;
        ChannelStripViewModel.UiDispatcher = queued.Add;
        try
        {
            var (vm, oldPlayer) = MakeStrip();
            vm.Play();
            oldPlayer.RaisePlaybackEnded(stillPlaying: false);

            var newPlayer = new FakeAudioPlayer();
            vm.Player = newPlayer;
            vm.IsPlaying = true;
            queued.ForEach(a => a());

            Assert.True(vm.IsPlaying);
            Assert.Null(newPlayer.LastSeek);
        }
        finally
        {
            ChannelStripViewModel.UiDispatcher = originalDispatcher;
        }
    }

    [Fact]
    public void DisplayVolume_IsVolumeAsPercent()
    {
        var (vm, _) = MakeStrip(volume: 0.5);

        Assert.Equal(50, vm.DisplayVolume);
    }

    [Fact]
    public void RefreshThemeDependentBindings_NotifiesPlayingAndFadeSettings()
    {
        var (vm, _) = MakeStrip();
        var notified = new List<string?>();
        vm.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

        vm.RefreshThemeDependentBindings();

        Assert.Equal(new[] { nameof(vm.IsPlaying), nameof(vm.IsFadeIn), nameof(vm.IsFadeOut) }, notified);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(42, true)]
    public void HasSceneTrack_OnlyForPersistedSceneTracks(int sceneTrackId, bool expected)
    {
        var (vm, _) = MakeStrip();

        vm.SceneTrackId = sceneTrackId;

        Assert.Equal(expected, vm.HasSceneTrack);
    }

    [Fact]
    public void VolumeChange_IsSavedOnTheTrack_AndLiveVolume()
    {
        var (vm, _) = MakeStrip();

        vm.Volume = 0.3;

        Assert.Equal(0.3, vm.Track!.Volume);
        Assert.Equal(0.3, vm.LiveVolume);
    }

    [Fact]
    public void VolumeChange_WithoutTrack_DoesNotThrow()
    {
        var (vm, player) = MakeStrip();
        vm.Track = null;

        vm.Volume = 0.3;

        Assert.Equal(0.3, player.Volume);
    }

    [Fact]
    public async Task Commands_WithoutPlayer_DoNothing()
    {
        var vm = new ChannelStripViewModel();

        vm.TogglePlay();
        vm.Play();
        vm.Pause();
        vm.Stop();
        await vm.FadeOut();

        Assert.False(vm.IsPlaying);
    }

    [Fact]
    public void Play_WhileAlreadyPlaying_DoesNotRestartThePlayer()
    {
        var (vm, player) = MakeStrip();

        vm.Play();
        vm.Play();

        Assert.Single(player.Calls, c => c == "Play");
    }

    [Fact]
    public void Pause_PausesThePlayer_AndClearsPlayingState()
    {
        var (vm, player) = MakeStrip();
        vm.Play();

        vm.Pause();

        Assert.False(vm.IsPlaying);
        Assert.Contains("Pause", player.Calls);
    }

    [Fact]
    public void FadeIn_RampsVolumeByEqualSteps()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.IsFadeIn = true;
        player.VolumeHistory.Clear();

        vm.Play();

        // 0 au démarrage, 3 paliers, puis la valeur cible réappliquée en fin de fade.
        AssertVolumes(new[] { 0, 0.3, 0.6, 0.9, 0.9 }, player.VolumeHistory);
        Assert.Equal(0.9, vm.LiveVolume, 6);
    }

    [Fact]
    public async Task Stop_DuringFadeIn_CancelsIt_AndRestoresTargetVolume()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.IsFadeIn = true;
        _fadeDelay.PauseAtWait(2);
        vm.Play();
        Assert.Equal(0.3, player.Volume, 6);

        vm.Stop();
        var afterStop = player.VolumeHistory.Count;
        await WaitUntilAsync(() => Math.Abs(player.Volume - 0.9) < 0.001);
        await Task.Delay(80);

        // Plus aucun palier après l'arrêt : seulement la valeur cible, remise d'un coup.
        Assert.All(player.VolumeHistory.Skip(afterStop), v => Assert.Equal(0.9, v, 6));
        Assert.False(vm.IsPlaying);
    }

    [Fact]
    public async Task FadeIn_WhenPlayerFails_LeavesTheStripStopped()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.IsFadeIn = true;
        player.ThrowOnVolume = v => v > 0;

        vm.Play();

        await WaitUntilAsync(() => !vm.IsPlaying);
    }

    [Fact]
    public async Task Stop_AfterACompletedFade_DoesNotThrow()
    {
        // Un fade terminé libère son CancellationTokenSource : le strip ne doit plus le garder,
        // sinon le prochain arrêt annulerait un objet déjà libéré.
        var (vm, _) = MakeStrip(volume: 0.9);
        vm.IsFadeIn = true;
        vm.Play();

        vm.Stop();
        vm.IsFadeIn = false;
        vm.Play();
        await vm.FadeOut();
        vm.Stop();

        Assert.False(vm.IsPlaying);
    }

    [Fact]
    public async Task FadeOut_RampsVolumeDownByEqualSteps_ThenRestoresIt()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.Play();
        player.VolumeHistory.Clear();

        await vm.FadeOut();

        AssertVolumes(new[] { 0.6, 0.3, 0, 0.9 }, player.VolumeHistory);
        Assert.Equal(0.9, vm.LiveVolume, 6);
    }

    [Fact]
    public async Task FadeOut_TakesTheConfiguredDuration()
    {
        var (vm, _) = MakeStrip();
        vm.Play();

        await vm.FadeOut();

        // 3 paliers de 20 ms, soit les 60 ms réglées : ni instantané, ni mal découpé.
        Assert.Equal(Enumerable.Repeat(TimeSpan.FromMilliseconds(20), 3), _fadeDelay.Requested);
    }

    [Fact]
    public void FadeIn_TakesTheConfiguredDuration()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.IsFadeIn = true;
        var volumeAtEachWait = new List<double>();
        _fadeDelay.OnDelay = () => volumeAtEachWait.Add(player.Volume);

        vm.Play();

        // 3 paliers de 20 ms, soit les 60 ms réglées, et chaque palier attend son tour : le volume
        // cible n'est atteint qu'après la dernière attente.
        Assert.Equal(Enumerable.Repeat(TimeSpan.FromMilliseconds(20), 3), _fadeDelay.Requested);
        AssertVolumes(new[] { 0, 0.3, 0.6 }, volumeAtEachWait);
        Assert.Equal(0.9, player.Volume, 6);
    }

    [Fact]
    public async Task FadeOut_WhenNotPlaying_DoesNothing()
    {
        var (vm, player) = MakeStrip(volume: 0.9);

        await vm.FadeOut();

        Assert.DoesNotContain("Stop", player.Calls);
        Assert.Equal(0.9, player.Volume);
    }

    [Fact]
    public async Task FadeOut_DuringFadeIn_CancelsTheFadeIn()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.IsFadeIn = true;
        _fadeDelay.PauseAtWait(2);
        vm.Play();
        Assert.Equal(0.3, player.Volume, 6);

        // L'annulation du fade in remet d'abord le volume cible (comme sur le fil UI, où elle passe
        // pendant la première attente du fade out), puis le fade out ne fait que descendre : aucune
        // remontée tant que le player n'est pas arrêté.
        var start = player.VolumeHistory.Count;
        var firstFadeOutWait = _fadeDelay.PauseAtWait(3);
        var fadeOut = vm.FadeOut();
        await WaitUntilAsync(() => Math.Abs(player.Volume - 0.9) < 0.001);
        firstFadeOutWait.Resume();
        await fadeOut;
        var duringFade = player.VolumeHistory.Skip(start).ToList();
        duringFade.RemoveAt(duringFade.Count - 1); // volume restauré après l'arrêt
        var descent = duringFade.SkipWhile(v => Math.Abs(v - 0.9) < 0.001).ToList();

        Assert.NotEmpty(descent);
        Assert.Equal(descent.OrderByDescending(v => v), descent);
    }

    [Fact]
    public async Task Stop_DuringFadeOut_RestoresVolumeForNextPlay()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.Play();
        _fadeDelay.PauseAtWait(2);
        var fade = vm.FadeOut();
        Assert.Equal(0.6, player.Volume, 6);

        vm.Stop();
        await fade;

        Assert.Equal(0.9, player.Volume, 6);
        Assert.Equal(0.9, vm.LiveVolume, 6);
    }

    // --- Volume général du mixeur ---

    [Fact]
    public void MasterVolume_ScalesThePlayer_WithoutTouchingTheChannelSetting()
    {
        var (vm, player) = MakeStrip(volume: 0.8);
        vm.Play();

        vm.MasterVolume = 0.5;

        Assert.Equal(0.4, player.Volume, 6);
        Assert.Equal(0.8, vm.Volume);
        Assert.Equal(0.8, vm.LiveVolume);
        Assert.Equal(80, vm.DisplayVolume);
    }

    [Fact]
    public void MasterVolume_AppliesToVolumeChanges_PlayAndNewPlayers()
    {
        var (vm, player) = MakeStrip(volume: 0.8);
        vm.MasterVolume = 0.5;

        vm.Volume = 0.6;
        Assert.Equal(0.3, player.Volume, 6);

        vm.Play();
        Assert.Equal(0.3, player.Volume, 6);

        var newPlayer = new FakeAudioPlayer();
        vm.Player = newPlayer;
        Assert.Equal(0.3, newPlayer.Volume, 6);
    }

    [Fact]
    public void MasterVolume_ScalesFadeInSteps()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.MasterVolume = 0.5;
        vm.IsFadeIn = true;
        player.VolumeHistory.Clear();

        vm.Play();

        AssertVolumes(new[] { 0, 0.15, 0.3, 0.45, 0.45 }, player.VolumeHistory);
        Assert.Equal(0.9, vm.LiveVolume, 6);
    }

    [Fact]
    public async Task MasterVolume_ScalesFadeOutSteps_AndTheRestoredVolume()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.MasterVolume = 0.5;
        vm.Play();
        player.VolumeHistory.Clear();

        await vm.FadeOut();

        AssertVolumes(new[] { 0.3, 0.15, 0, 0.45 }, player.VolumeHistory);
    }

    [Fact]
    public async Task MasterVolumeChange_DuringAFade_IsPickedUpByTheNextSteps()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.Play();
        var pause = _fadeDelay.PauseAtWait(2);
        var fade = vm.FadeOut();
        Assert.Equal(0.6, player.Volume, 6);
        var countBefore = player.VolumeHistory.Count;

        vm.MasterVolume = 0.5;
        // Pas de saut immédiat au milieu du fondu : rien n'est écrit tant que le palier suivant n'arrive pas.
        Assert.Equal(countBefore, player.VolumeHistory.Count);

        pause.Resume();
        await fade;
        AssertVolumes(new[] { 0.15, 0, 0.45 }, player.VolumeHistory.Skip(countBefore));
    }

    [Fact]
    public void MasterVolume_WithoutPlayer_DoesNotThrow()
    {
        var vm = new ChannelStripViewModel();

        vm.MasterVolume = 0.5;

        Assert.Equal(0.5, vm.MasterVolume);
    }

    // --- Canal coupé ---

    [Fact]
    public void Mute_SilencesThePlayer_WithoutStoppingIt_ThenRestoresTheVolume()
    {
        var (vm, player) = MakeStrip(volume: 0.8);
        vm.MasterVolume = 0.5;
        vm.Play();

        vm.ToggleMute();
        Assert.True(vm.IsMuted);
        Assert.Equal(0, player.Volume);
        Assert.True(player.IsPlaying);
        Assert.Equal(0.8, vm.Volume);

        vm.ToggleMute();
        Assert.False(vm.IsMuted);
        Assert.Equal(0.4, player.Volume, 6);
    }

    [Fact]
    public void Mute_StaysSilentThroughVolumeChanges_PlayAndNewPlayers()
    {
        var (vm, player) = MakeStrip(volume: 0.8);
        vm.IsMuted = true;

        vm.Volume = 0.6;
        Assert.Equal(0, player.Volume);
        vm.Play();
        Assert.Equal(0, player.Volume);

        var newPlayer = new FakeAudioPlayer();
        vm.Player = newPlayer;
        Assert.Equal(0, newPlayer.Volume);
    }

    [Fact]
    public async Task Mute_DuringAFade_IsPickedUpByTheNextSteps()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.Play();
        var pause = _fadeDelay.PauseAtWait(2);
        var fade = vm.FadeOut();
        Assert.Equal(0.6, player.Volume, 6);
        var countBefore = player.VolumeHistory.Count;

        vm.IsMuted = true;
        // Pas de coupure immédiate au milieu du fondu : rien n'est écrit tant que le palier suivant n'arrive pas.
        Assert.Equal(countBefore, player.VolumeHistory.Count);

        pause.Resume();
        await fade;
        AssertVolumes(new[] { 0.0, 0, 0 }, player.VolumeHistory.Skip(countBefore));
    }

    // --- Effet ponctuel ---

    [Fact]
    public void OneShot_RestartsFromTheBeginningOnEveryTap_WithoutPausing()
    {
        var (vm, player) = MakeStrip(volume: 0.7);
        vm.IsLooping = true;
        vm.IsOneShot = true;

        vm.TogglePlay();
        player.MoveTo(42);
        vm.TogglePlay();

        Assert.Equal(new[] { "Seek", "Play", "Seek", "Play" }, player.Calls);
        Assert.Equal(0, player.CurrentPosition);
        Assert.True(vm.IsPlaying);
        Assert.False(player.Loop);
        Assert.Equal(0.7, player.Volume, 6);
    }

    [Fact]
    public void OneShot_NeverLoops_AndLoopingComesBackWhenItIsTurnedOff()
    {
        var (vm, player) = MakeStrip();
        vm.IsOneShot = true;

        vm.IsLooping = true;
        Assert.False(player.Loop);

        vm.IsOneShot = false;
        Assert.True(player.Loop);

        vm.IsOneShot = true;
        var newPlayer = new FakeAudioPlayer();
        vm.Player = newPlayer;
        Assert.False(newPlayer.Loop);
    }

    [Fact]
    public async Task OneShot_CancelsARunningFade_AndIgnoresFadeIn()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.Play();
        _fadeDelay.PauseAtWait(2);
        var fade = vm.FadeOut();
        Assert.Equal(0.6, player.Volume, 6);
        vm.IsOneShot = true;
        vm.IsFadeIn = true;

        vm.TogglePlay();
        await fade;

        // Le fondu interrompu n'arrête pas l'effet relancé, et l'effet part à plein volume.
        Assert.True(player.IsPlaying);
        Assert.Equal(0.9, player.Volume, 6);
        Assert.DoesNotContain("Stop", player.Calls);
    }

    // --- Progression ---

    [Fact]
    public void RefreshProgress_ReadsThePlayerPosition()
    {
        var (vm, player) = MakeStrip();

        player.MoveTo(25);
        vm.RefreshProgress();
        Assert.Equal(0.25, vm.Progress, 6);

        player.MoveTo(150);
        vm.RefreshProgress();
        Assert.Equal(1, vm.Progress);
    }

    [Fact]
    public void RefreshProgress_WithoutPlayer_IsZero()
    {
        var vm = new ChannelStripViewModel { Progress = 0.5 };

        vm.RefreshProgress();

        Assert.Equal(0, vm.Progress);
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, false, true)]
    [InlineData(true, true, true)]
    public void ShowsProgress_OnlyForTracksThatEnd(bool isLooping, bool isOneShot, bool expected)
    {
        var vm = new ChannelStripViewModel { IsLooping = isLooping, IsOneShot = isOneShot };

        Assert.Equal(expected, vm.ShowsProgress);
    }

    [Fact]
    public void ShowsProgress_IsNotifiedWhenLoopOrOneShotChange()
    {
        var vm = new ChannelStripViewModel { IsLooping = true };
        var notified = new List<string?>();
        vm.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

        vm.IsLooping = false;
        vm.IsOneShot = true;

        Assert.Equal(2, notified.Count(n => n == nameof(vm.ShowsProgress)));
    }

    [Fact]
    public async Task Play_AfterPauseDuringFadeOut_CancelsTheFadeOut()
    {
        var (vm, player) = MakeStrip(volume: 0.9);
        vm.Play();
        _fadeDelay.PauseAtWait(2);
        var fade = vm.FadeOut();
        Assert.Equal(0.6, player.Volume, 6);

        vm.Pause();
        vm.Play();
        await fade;

        // Le fade out interrompu ne doit pas arrêter la lecture relancée.
        Assert.True(player.IsPlaying);
        Assert.True(vm.IsPlaying);
        Assert.DoesNotContain("Stop", player.Calls);
    }
}

/// <summary>
/// Attente de fondu factice : note chaque durée demandée et rend la main tout de suite, sauf à
/// les attentes choisies par PauseAtWait, qui restent suspendues jusqu'à Resume ou à l'annulation du
/// fondu. Le fondu s'exécute alors sans temps réel, et un test peut agir pile entre deux paliers.
/// </summary>
internal sealed class FakeFadeDelay
{
    private readonly Dictionary<int, FadePause> _pauses = new();

    /// <summary>Durées demandées, dans l'ordre, tous fondus confondus.</summary>
    public List<TimeSpan> Requested { get; } = new();

    /// <summary>Appelé à chaque attente, avant qu'elle ne rende la main.</summary>
    public Action? OnDelay { get; set; }

    /// <summary>Suspend la n-ième attente demandée (à partir de 1), tous fondus confondus.</summary>
    public FadePause PauseAtWait(int wait)
    {
        var pause = new FadePause();
        _pauses[wait] = pause;
        return pause;
    }

    public Task Delay(TimeSpan duration, CancellationToken token)
    {
        Requested.Add(duration);
        OnDelay?.Invoke();
        if (token.IsCancellationRequested)
            return Task.FromCanceled(token);
        if (!_pauses.TryGetValue(Requested.Count, out var pause))
            return Task.CompletedTask;

        token.Register(() => pause.Completion.TrySetCanceled(token));
        return pause.Completion.Task;
    }

    internal sealed class FadePause
    {
        public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Resume() => Completion.TrySetResult();
    }
}

/// <summary>Player factice : enregistre les appels et volumes pour vérifier les fades sans audio réel.</summary>
internal sealed class FakeAudioPlayer : IAudioPlayer
{
    public event EventHandler? PlaybackEnded;
    public event EventHandler? Error;

    private double _volume = 1;

    public List<string> Calls { get; } = new();
    public List<double> VolumeHistory { get; } = new();
    public double? LastSeek { get; private set; }

    public double Duration => 100;
    public double CurrentPosition { get; private set; }
    public double Volume
    {
        get => _volume;
        set
        {
            if (ThrowOnVolume?.Invoke(value) == true)
                throw new InvalidOperationException("Player natif en échec (simulé).");
            _volume = value;
            VolumeHistory.Add(value);
        }
    }

    /// <summary>Simule une erreur du player natif pour certains volumes (cf. échec de fade in).</summary>
    public Func<double, bool>? ThrowOnVolume { get; set; }

    public bool HasPlaybackEndedSubscribers => PlaybackEnded != null;
    public double Balance { get; set; }
    public double Speed { get; set; } = 1;
    public double MinimumSpeed => 1;
    public double MaximumSpeed => 1;
    public bool CanSetSpeed => false;
    public bool CanSeek => true;
    public bool IsPlaying { get; private set; }
    public bool Loop { get; set; }

    public void Play() { IsPlaying = true; Calls.Add("Play"); }
    public void Pause() { IsPlaying = false; Calls.Add("Pause"); }
    public void Stop() { IsPlaying = false; Calls.Add("Stop"); }
    public void Seek(double position) { CurrentPosition = position; LastSeek = position; Calls.Add("Seek"); }
    public void MoveTo(double position) => CurrentPosition = position;
    public void SetSource(Stream stream) { }
    public void Dispose() => Calls.Add("Dispose");

    public void RaisePlaybackEnded(bool stillPlaying)
    {
        IsPlaying = stillPlaying;
        PlaybackEnded?.Invoke(this, EventArgs.Empty);
    }

    // Évite l'avertissement "événement jamais utilisé" — le contrat IAudioPlayer l'impose.
    public void RaiseError() => Error?.Invoke(this, EventArgs.Empty);
}
