# Diffusion Discord : plan d'implémentation

> **Exécution :** `izanagi:task-loop` exécute ce plan tranche par tranche. Les étapes sont des cases à cocher (`- [ ]`).

**But :** diffuser le son de Resonance dans un salon vocal Discord, depuis Windows, par le bot de l'utilisateur.

**Architecture :** `Resonance.Core` porte les décisions (démarrage, arrêt, reprise, silence, secret), sans rien connaître de Discord ni de Windows, derrière quatre petites interfaces. `Resonance/Platforms/Windows/Broadcast/` les implémente : capture du son du processus par NAudio, liaison vocale par Discord.Net. Sur les autres systèmes, rien n'est enregistré et le bouton n'existe pas.

**Pile :** .NET 10, xUnit 2.9.3, CommunityToolkit.Mvvm, MAUI ; sur Windows seulement, Discord.Net 3.20.2 corrigé, NAudio.Wasapi 3.4.0, libdave 1.2.1.9, libsodium 1.0.23, OpusDotNet.opus.win-x64 1.3.1.

**Spec :** `docs/specs/2026-12-02-resonance-design.md`, décisions D12 à D17, règles DIS-01 à DIS-13 et TRV-01.

## Coutures

- `AudioFramer` (unit) : le découpage du son reçu en blocs de 20 ms.
- `BotSecret` et `SecretRedactor` (unit) : le code secret ne sort jamais en clair dans un texte.
- `BroadcastSession` (unit) : les états, l'envoi des blocs, la reprise et l'arrêt, avec une liaison, une source et une horloge factices.
- `BroadcastService` (unit) : ce qui se passe au clic selon le bot et le salon retenus.
- `BotInvite` (unit) : le lien d'invitation et ses droits.
- `BroadcastGate` (unit) : quand le silence commence et finit.

La capture, Discord et les écrans ne passent par aucune couche de test déclarée : ils se vérifient à la main.

## Contraintes globales

- Le paquet `libdave` est épinglé à `[1.2.1.9]`. La version 1.3.0 a changé son interface, et Discord refuse alors chaque membre du salon.
- Les paquets Discord, NAudio et natifs ne sont référencés que pour la cible Windows. `Resonance.Core` n'en référence aucun.
- Format du son : 48 000 Hz, stéréo, 16 bits. Un bloc dure 20 ms et fait 3 840 octets.
- Droits demandés par le bot : 3146752 (voir les salons, se connecter, parler), rien d'autre (DIS-12). Il rejoint le salon en sourdine (`selfDeaf: true`).
- Le bouton n'existe que sur Windows, à partir de la build 19041 (DIS-01). L'appli elle-même continue de se lancer depuis la build 17763.
- Le code secret n'est écrit que par `SecureStorage`. Ni Preferences, ni base, ni pack, ni journal (DIS-11).
- Aucune erreur de Discord ou de capture n'arrête la lecture sur l'appareil (DIS-10).
- `Resonance.Core` ne contient aucun texte localisé. Tout texte d'écran est dans `AppStrings.resx` et `AppStrings.en.resx`.
- Vocabulaire de `CONTEXT.md` : diffusion, bot, salon, écoute. Dans le code : `Broadcast`, `Bot`, `VoiceChannel`, `Listening`.
- Vérification : `scripts/check.sh`. Test manuel de ce jalon : `dotnet build Resonance/Resonance.csproj -f net10.0-windows10.0.19041.0 -t:Run`. L'absence du bouton se contrôle sur l'émulateur Android.
- Pas de couche fonctionnelle dans `harness.md` : aucune tranche n'a de ligne **Acceptance**.
- L'annexe de couverture est mise à jour par la tâche qui ajoute les tests d'une règle.

## Points de revue

- Code secret collé avec des espaces ou un retour à la ligne : il est nettoyé avant usage (tâche 2).
- Code secret régénéré chez Discord depuis le dernier lancement : le clic redemande un code, sans boucle ni plantage (tâche 6).
- Double clic rapide sur le bouton : une seule connexion (tâche 3).
- Arrêt demandé pendant la connexion ou pendant la reprise : la diffusion s'arrête et ne repart pas d'elle-même (tâches 3 et 8).
- Capture du son interrompue par Windows : la diffusion s'arrête et prévient, au lieu de rester « en diffusion » et muette (tâche 3).

Cas limites de la reprise (règle choisie par ce plan : essai immédiat, puis toutes les 5 secondes, pendant 60 secondes depuis la coupure), tous à la tâche 8 :

- un essai réussit juste avant 60 s : la diffusion continue ;
- 60 s atteintes pile : arrêt, aucun nouvel essai ;
- un essai encore en cours à 60 s : il est abandonné ;
- une seconde coupure après une reprise réussie : le délai repart de zéro.

Cas limites du silence (règle choisie par ce plan : il commence avant la lecture et finit 300 ms après ; l'essai a mesuré 74 ms de son résiduel), à la tâche 7 :

- une écoute qui échoue au démarrage : le silence ne reste pas bloqué (étape 3, vérifié par relecture : `AudioPlayerService` n'a pas de couche de test) ;
- deux écoutes enchaînées en moins de 300 ms : pas de son entre les deux ;
- 300 ms atteintes pile : le son passe.

---

## Slice 1: le son de Resonance passe dans un salon

**Try it:** sur Windows, cliquer le bouton Discord du mixeur, coller le code du bot, choisir un salon, lancer une scène : on l'entend dans Discord. Cliquer encore : le bot part.

**Risk:** high (code secret de l'utilisateur, nouvelles dépendances natives).

**Depends on:** none

**Test data:** un bot Discord déjà invité sur un serveur, de l'utilisateur, celui de l'essai du 2027-01-02. L'utilisateur saisit lui-même son code.

### Task 1: paquets de Discord.Net corrigé

**Seams:** aucune : la tâche livre des paquets, prouvés par la compilation.

**Files:**
- Create: `tools/discord-net/build.ps1`, `tools/discord-net/3288.patch`, `tools/discord-net/3306.patch`, `tools/discord-net/README.md`
- Create: `tools/discord-net/packages/` (`Discord.Net.Core`, `.Rest`, `.WebSocket`, `.Dave`, version `3.20.2-resonance.1`)
- Create: `nuget.config`, `THIRD-PARTY-NOTICES.txt`
- Change: `Resonance/Resonance.csproj`

**Interfaces:**
- Produces: les références de paquets de la cible Windows, sous la condition `$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'windows'`.

- [x] **Step 1: écrire `build.ps1`** : clone l'étiquette `3.20.2` de `discord-net/Discord.Net` dans un dossier temporaire, applique les deux correctifs, puis lance `dotnet pack -c Release -p:TargetFrameworks=net10.0 -p:Version=3.20.2-resonance.1` sur les quatre projets (`tools/Discord.Net.Dave` compris), vers `tools/discord-net/packages`. Il s'arrête à la première erreur.
- [x] **Step 2: lancer le script** et constater les quatre `.nupkg`, chacun avec `lib/net10.0/<nom>.dll`.
- [x] **Step 3: écrire `nuget.config`** : sources `nuget.org` et `tools/discord-net/packages`, avec `packageSourceMapping` : `Discord.Net.*` ne vient que du dossier local, `*` vient de `nuget.org`.
- [x] **Step 4: ajouter les références** à `Resonance.csproj`, avec en commentaire la raison de l'épinglage de `libdave` et celle des paquets locaux.
- [x] **Step 5: écrire `THIRD-PARTY-NOTICES.txt`** : licence de Discord.Net, NAudio, libdave, libsodium et Opus, recopiée de chaque paquet ou de son dépôt ; le fichier est copié à côté de l'exe. `README.md` du dossier dit quand le supprimer : dès qu'une version publiée de Discord.Net contient les PR 3288 et 3306.
- [x] **Step 6: compiler** : `dotnet build Resonance/Resonance.csproj -c Release -f net10.0-windows10.0.19041.0` réussit, et `libdave.dll`, `libsodium.dll` et `opus.dll` sont dans la sortie. Même commande avec `-f net10.0-android` : aucune de ces DLL.
- [x] **Step 7: commiter**

### Task 2: blocs de son et code secret

**Seams:** `AudioFramer`, `BotSecret`, `SecretRedactor`

**Files:**
- Create: `Resonance.Core/Services/Broadcast/AudioFramer.cs`, `BotSecret.cs`, `SecretRedactor.cs`
- Change: `Resonance/Services/CrashLogger.cs`
- Test: `Resonance.Tests/BroadcastAudioTests.cs`, `Resonance.Tests/BotSecretTests.cs`

**Interfaces:**
- Produces: `AudioFramer.FrameBytes` (const int, 3840) ; `void AudioFramer.Push(ReadOnlySpan<byte> data, Action<byte[]> onFrame)`, qui garde le reste pour l'appel suivant.
- Produces: `static BotSecret? BotSecret.Parse(string? text)` ; `string Reveal()` ; `ToString()` rend `"***"`.
- Produces: `static void SecretRedactor.Protect(BotSecret secret)`, `static string SecretRedactor.Redact(string text)`.

- [x] **Step 1: écrire les tests**
  - `Push_KeepsTheRemainder` : 5 000 octets puis 2 680 octets donnent 1 bloc, puis 1 bloc ; les octets sortent dans l'ordre.
  - `Push_LargeBuffer_GivesSeveralFrames` : 11 520 octets donnent 3 blocs ; un envoi vide n'en donne aucun.
  - `Parse_TrimsPastedText` : `" abc.def\r\n"` donne `Reveal() == "abc.def"` ; `null`, `""` et `"  "` donnent `null`.
  - `ToString_HidesTheSecret` : `$"{secret}"` vaut `"***"`.
  - `Redact_RemovesAProtectedSecret` : le texte `"token abc.def refused"` devient `"token *** refused"` ; un texte sans secret est inchangé.
- [x] **Step 2: lancer** `dotnet test Resonance.Tests/Resonance.Tests.csproj -c Release --filter "FullyQualifiedName~Broadcast|FullyQualifiedName~BotSecret"` et constater l'échec de compilation.
- [x] **Step 3: écrire les trois types.**
- [x] **Step 4: faire passer chaque ligne de `CrashLogger.Log` par `SecretRedactor.Redact`.** « Nous écrire » lit ce journal : il est couvert du même coup.
- [x] **Step 5: relancer les tests**, constater le succès, puis commiter.

### Task 3: session de diffusion

**Seams:** `BroadcastSession`

**Files:**
- Create: `Resonance.Core/Services/Broadcast/IVoiceLink.cs`, `IAppAudioSource.cs`, `VoiceChannelRef.cs`, `BroadcastSession.cs`
- Test: `Resonance.Tests/BroadcastSessionTests.cs` (avec ses `FakeVoiceLink` et `FakeAudioSource`)

**Interfaces:**
- Produces:
  - `sealed record VoiceChannelRef(ulong GuildId, ulong ChannelId, string GuildName, string ChannelName)`
  - `enum BroadcastState { Stopped, Connecting, Live }`, `enum BroadcastFailure { ConnectionLost, CaptureStopped }`, `enum LoginOutcome { Accepted, Refused, Unreachable }`
  - `interface IVoiceLink` : `Task<LoginOutcome> LoginAsync(BotSecret secret, CancellationToken ct)`, `Task<IReadOnlyList<VoiceChannelRef>> GetChannelsAsync(CancellationToken ct)`, `Task JoinAsync(VoiceChannelRef channel, CancellationToken ct)`, `ValueTask SendAsync(ReadOnlyMemory<byte> frame, CancellationToken ct)`, `Task LeaveAsync()`, `Task LogoutAsync()`, `event Action? Dropped`
  - `interface IAppAudioSource` : `IAsyncEnumerable<byte[]> ReadFramesAsync(CancellationToken ct)`
  - `BroadcastSession(IVoiceLink link, IAppAudioSource source)` : `BroadcastState State`, `event Action<BroadcastState>? StateChanged`, `event Action<BroadcastFailure>? Failed`, `Task StartAsync(VoiceChannelRef channel)`, `Task StopAsync()`

- [x] **Step 1: écrire les tests**
  - `Start_GoesThroughConnectingThenLive` : états reçus `[Connecting, Live]`.
  - `Live_SendsEveryFrameInOrder` : trois blocs de la source arrivent à la liaison, dans l'ordre.
  - `Start_Twice_JoinsOnce` : deux appels simultanés, `JoinCount == 1`.
  - `Start_WhenJoinFails_ReturnsToStopped` : l'exception remonte à l'appelant, `State == Stopped`, le salon est quitté.
  - `Stop_WhileConnecting_NeverGoesLive` : `Live` n'apparaît pas, `LeaveCount == 1`.
  - `CaptureEnds_StopsAndReports` : `Failed` reçoit `CaptureStopped`, `State == Stopped`.
  - `Dropped_StopsAndReports` : `Failed` reçoit `ConnectionLost` (remplacé à la tâche 8).
- [x] **Step 2: lancer les tests** et constater l'échec.
- [x] **Step 3: écrire `BroadcastSession`.** Les événements partent du fil de travail ; l'écran revient lui-même sur le fil principal.
- [x] **Step 4: relancer**, constater le succès, commiter.

### Task 4: capture et liaison sur Windows

**Seams:** aucune : adaptateurs vérifiés à la main.

**Files:**
- Create: `Resonance/Platforms/Windows/Broadcast/ProcessAudioSource.cs`, `DiscordVoiceLink.cs`

**Interfaces:**
- Consumes: `AudioFramer`, `BotSecret`, `IVoiceLink`, `IAppAudioSource`, `VoiceChannelRef`, `LoginOutcome`.
- Produces: `static bool ProcessAudioSource.IsSupported` (build 19041 ou plus) ; les deux classes, avec un constructeur sans paramètre.

- [x] **Step 1: écrire `ProcessAudioSource`** : `WasapiRecorderBuilder().WithProcessLoopback((uint)Environment.ProcessId, ProcessLoopbackMode.IncludeTargetProcessTree)`, format des contraintes globales. File de 10 blocs qui jette le plus ancien, pour ne pas accumuler de retard.
- [x] **Step 2: écrire `DiscordVoiceLink`** : intentions `Guilds | GuildVoiceStates`, `EnableVoiceDaveEncryption = true`, `CreatePCMStream(AudioApplication.Music, bitrate: 128 * 1024, bufferMillis: 100)`. `HttpException` 401 et `ArgumentException` à la connexion rendent `Refused` ; les autres échecs et 30 s sans réponse rendent `Unreachable`. Les salons sont triés par serveur puis par position, sans les salons de conférence. `LoginAsync` appelle `SecretRedactor.Protect` avant toute autre chose.
- [x] **Step 3: journal** : seuls les avertissements et erreurs de Discord.Net vont dans `crash.log`, sans la trace native de `libdave`.
- [x] **Step 4: compiler** la cible Windows en Release, sans avertissement nouveau, puis commiter.

### Task 5: bouton du mixeur

**Seams:** aucune : écran, essayé à la main.

**Files:**
- Create: `Resonance/Services/Broadcast/BotSecretStore.cs`, `Resonance/Features/AudioMixer/BroadcastViewModel.cs`
- Create: `Resonance.Core/Services/Broadcast/IBotSecretStore.cs`
- Change: `Resonance/Components/MixerGlobalControls/MixerGlobalControlsView.xaml`, `Resonance/Features/AudioMixer/AudioMixerViewModel.cs`, `Resonance/MauiProgram.cs`, `Resonance/Strings/AppStrings.resx`, `AppStrings.en.resx`

**Interfaces:**
- Consumes: `BroadcastSession`, `IVoiceLink`.
- Produces: `interface IBotSecretStore` : `Task<BotSecret?> ReadAsync()`, `Task SaveAsync(BotSecret secret)`, `Task DeleteAsync()` (clé `discord_bot_secret` de `SecureStorage`).
- Produces: `AudioMixerViewModel.Broadcast`, un `BroadcastViewModel?` nul hors de Windows ou si `IsSupported` est faux ; `ToggleCommand`, `BroadcastState State`.

- [x] **Step 1: enregistrer les services** dans `MauiProgram`, sous `#if WINDOWS`.
- [x] **Step 2: ajouter le bouton** entre « tout arrêter » et le volume général, avec `BrandFont.Discord`, présent seulement si `Broadcast` n'est pas nul. Trois aspects : discret (arrêté), clignotant (en connexion), vert `#7FD38B` (en diffusion). L'infobulle et la lecture d'écran disent l'état.
- [x] **Step 3: premier clic sans code** : boîte de saisie masquée du code secret. Le code n'est enregistré que si Discord l'accepte. Puis liste des salons, « serveur / salon ».
- [x] **Step 4: erreurs** : code refusé, Discord injoignable, aucun salon visible, connexion perdue, capture arrêtée. Un message par cas, en français et en anglais.
- [x] **Step 5: vérifier** : essai de la ligne **Try it** par l'utilisateur ; sur l'émulateur Android, le mixeur est inchangé. Commiter.

---

## Slice 2: le guide, le salon retenu et l'oubli du bot

**Try it:** oublier le bot dans les réglages, recliquer le bouton : le guide mène de la création du bot à la diffusion. Relancer l'appli, cliquer : le bot rejoint directement le même salon. Changer de salon par le menu.

**Risk:** high (code secret de l'utilisateur).

**Depends on:** 1

**Test data:** le bot et le serveur de la tranche 1, de l'utilisateur.

### Task 6: décisions au clic

**Seams:** `BroadcastService`, `BotInvite`

**Files:**
- Create: `Resonance.Core/Services/Broadcast/BroadcastService.cs`, `BotInvite.cs`, `IVoiceChannelStore.cs`
- Create: `Resonance/Services/Broadcast/VoiceChannelStore.cs` (Preferences, clé `discord_last_channel`)
- Create: `Resonance/Components/Dialogs/BotGuideDialog.xaml`, `.xaml.cs`, `BotGuideDialogViewModel.cs`
- Change: `Resonance.Core/Services/Broadcast/IVoiceLink.cs`, `DiscordVoiceLink.cs`, `BroadcastViewModel.cs`, `MixerGlobalControlsView.xaml`, `SettingsPage.xaml`, `SettingsViewModel.cs`, `AppStrings.resx`, `AppStrings.en.resx`
- Test: `Resonance.Tests/BroadcastServiceTests.cs`

**Interfaces:**
- Consumes: `BroadcastSession`, `IVoiceLink`, `IBotSecretStore`.
- Produces:
  - `interface IVoiceChannelStore` : `VoiceChannelRef? Last { get; set; }`
  - `IVoiceLink.GetApplicationIdAsync(CancellationToken ct)`, `Task<ulong>`
  - `static Uri BotInvite.LinkFor(ulong applicationId)`
  - `enum StartOutcome { Started, NeedsBot, BotRefused, NeedsChannel, Unreachable }`
  - `BroadcastService(BroadcastSession session, IVoiceLink link, IBotSecretStore secrets, IVoiceChannelStore channels)` : `Task<StartOutcome> StartAsync()`, `Task<LoginOutcome> RegisterBotAsync(BotSecret secret)`, `Task StartInAsync(VoiceChannelRef channel)`, `Task ForgetBotAsync()`, `Task<bool> HasBotAsync()`

- [ ] **Step 1: écrire les tests**
  - `Start_WithoutBot_AsksForOne` : `NeedsBot`, aucune connexion.
  - `Start_WithARefusedSecret_ReportsIt` : `BotRefused`, le salon retenu est gardé.
  - `Start_WithoutChannel_AsksForOne` et `Start_WhenTheChannelIsGone_AsksForOne` : `NeedsChannel`, aucun salon rejoint.
  - `Start_WithAKnownChannel_JoinsIt` : `Started`, salon rejoint égal à `Last`.
  - `Start_Offline_KeepsEverything` : `Unreachable`, code et salon gardés.
  - `StartIn_RemembersTheChannel` : `Last` change seulement après une connexion réussie.
  - `RegisterBot_SavesOnlyAnAcceptedSecret` : `Refused` et `Unreachable` n'enregistrent rien.
  - `ForgetBot_StopsThenErasesBoth` : session arrêtée, code supprimé, `Last` nul.
  - `LinkFor_AsksOnlyForThreeRights` : `https://discord.com/oauth2/authorize?client_id=42&scope=bot&permissions=3146752`.
- [ ] **Step 2: lancer les tests**, constater l'échec, écrire les types, constater le succès, commiter.
- [ ] **Step 3: écrire le guide**, en quatre pages : créer le bot (ouvre `https://discord.com/developers/applications`), coller son code (saisie masquée, vérifiée avant de continuer), l'inviter (ouvre le lien, et passe seul à la suite quand un salon devient visible), couper le bot pour soi seul (clic droit sur le bot dans Discord, « Rendre muet »). Il remplace la boîte de la tâche 5 et se rouvre, à la page du code, sur `BotRefused`.
- [ ] **Step 4: ajouter le menu** à côté du bouton : « Changer de salon » et « Revoir le guide ».
- [ ] **Step 5: ajouter « Oublier ce bot »** aux réglages, après confirmation, visible seulement si `HasBotAsync()` est vrai.
- [ ] **Step 6: vérifier** la ligne **Try it** par l'utilisateur ; sur l'émulateur, les réglages sont inchangés. Commiter.

---

## Slice 3: rien ne fuit, rien ne casse

**Try it:** pendant une diffusion, écouter une piste de la bibliothèque : Discord se tait, puis l'ambiance revient. Couper Internet dix secondes : la diffusion repart seule. Fermer Resonance : le bot quitte le salon.

**Risk:** normal.

**Depends on:** 1, 2

**Test data:** le bot et le serveur de la tranche 1, de l'utilisateur.

### Task 7: silence pendant une écoute

**Seams:** `BroadcastGate`, `BroadcastSession`

**Files:**
- Create: `Resonance.Core/Services/Broadcast/BroadcastGate.cs`
- Change: `BroadcastSession.cs`, `Resonance/Services/AudioPlayerService.cs`, `Resonance/MauiProgram.cs`
- Change: `Resonance.Tests/Resonance.Tests.csproj` (`Microsoft.Extensions.TimeProvider.Testing` 10.11.1)
- Test: `Resonance.Tests/BroadcastGateTests.cs`, `BroadcastSessionTests.cs`

**Interfaces:**
- Produces: `BroadcastGate(TimeProvider time)` : `void Close()`, `void Open()`, `bool IsSilent`, `static readonly TimeSpan Tail` (300 ms).
- Produces: `BroadcastSession(IVoiceLink link, IAppAudioSource source, BroadcastGate gate)`.

- [ ] **Step 1: écrire les tests**
  - `Close_IsSilentAtOnce` ; `Open_StaysSilentForTheTail` : silencieux à 299 ms, plus à 300 ms.
  - `CloseAgain_DuringTheTail_StaysSilent` : fermé 100 ms après `Open`, encore silencieux 1 s plus tard.
  - `Live_WhileSilent_SendsZeros` : le bloc envoyé fait 3 840 octets, tous nuls ; le nombre de blocs ne change pas.
- [ ] **Step 2: lancer les tests**, constater l'échec, écrire le code, constater le succès.
- [ ] **Step 3: brancher `AudioPlayerService`** : `Close()` avant `_player.Play()`, `Open()` dans `Cleanup()`, atteint aussi si `Play()` échoue. Toutes les écoutes (bibliothèque, sélecteur, fiche d'une piste) passent par ce service ; le mixeur n'y passe pas.
- [ ] **Step 4: commiter**

### Task 8: reprise et fermeture

**Seams:** `BroadcastSession`

**Files:**
- Change: `BroadcastSession.cs`, `DiscordVoiceLink.cs`, `BroadcastViewModel.cs`, `Resonance/App.xaml.cs`, `AppStrings.resx`, `AppStrings.en.resx`
- Test: `Resonance.Tests/BroadcastSessionTests.cs`

**Interfaces:**
- Produces: `BroadcastSession(IVoiceLink link, IAppAudioSource source, BroadcastGate gate, TimeProvider time)` ; `static readonly TimeSpan RetryEvery` (5 s), `static readonly TimeSpan GiveUpAfter` (60 s).

- [ ] **Step 1: écrire les tests**, avec `FakeTimeProvider`
  - `Dropped_ReconnectsAlone` : états `[Connecting, Live, Connecting, Live]`, aucun `Failed`. Remplace `Dropped_StopsAndReports`.
  - `Dropped_SucceedsOnTheLastTry` : échecs jusqu'à 50 s, succès à 55 s, `State == Live`.
  - `Dropped_GivesUpAfterAMinute` : à 60 s, `Failed` reçoit `ConnectionLost` une seule fois, `State == Stopped`, plus aucun essai ensuite.
  - `Dropped_AbandonsATryStillRunning` : un essai qui ne répond jamais est annulé à 60 s.
  - `DroppedAgain_StartsANewMinute` : seconde coupure à 40 s, encore en reprise à 90 s.
  - `Stop_WhileReconnecting_StaysStopped` : aucun essai ni `Failed` après l'arrêt.
  - `WhileReconnecting_FramesAreDropped` : à la reprise, le premier bloc envoyé est le plus récent.
- [ ] **Step 2: lancer les tests**, constater l'échec, écrire la reprise, constater le succès.
- [ ] **Step 3: fermeture** : sur `Window.Destroying`, `StopAsync` puis `LogoutAsync`, 2 secondes au plus, sans bloquer la fermeture au-delà.
- [ ] **Step 4: vérifier** la ligne **Try it** par l'utilisateur, puis une diffusion d'une heure. Commiter.

### Task 9: version du Store et textes publics

**Seams:** aucune : empaquetage et documentation.

**Files:**
- Change: `docs/specs/2026-12-02-resonance-design.md`, `docs/specs/2026-12-02-resonance-couverture.md`, `README.md`, `README.fr.md`, `Website/privacy.html`, `Website/en/privacy.html`

- [ ] **Step 1: essayer la version installeur et la version Store** : produire les deux avec les commandes de `Deploy/Build-Release.ps1`, sans rien publier, et contrôler que la diffusion marche dans chacune. Le MSIX s'enregistre en mode développeur avec `Add-AppxPackage -Register`.
- [ ] **Step 2: spec** : retirer « l'appli ne les applique pas encore » de la section DIS et « à venir » de TRV-01.
- [ ] **Step 3: textes publics** : le README cite la fonction (Windows). La page de confidentialité dit que le son part chez Discord seulement quand l'utilisateur lance la diffusion, et que le code du bot reste sur l'appareil.
- [ ] **Step 4: notices tierces** : ajouter à `THIRD-PARTY-NOTICES.txt` les licences de Newtonsoft.Json et de ce que `libdave.dll` embarque (mlspp, nlohmann/json et sa bibliothèque TLS, à identifier), et de toute autre dépendance livrée par ces paquets.
- [ ] **Step 5: commiter**
