# Journal, plan: docs/plans/2027-01-02-discord-diffusion.md, slice 1

## Contrôles avant la première tâche

- Tâches 1 et 4 : la 1 pose les paquets Windows, la 4 les consomme. Concordent.
- Tâches 2 et 3 : la 2 produit `AudioFramer.FrameBytes` et `BotSecret`, la 3 emploie `BotSecret` dans `IVoiceLink`. Concordent.
- Tâches 2 et 4 : `SecretRedactor.Protect` est appelé par `DiscordVoiceLink.LoginAsync`. Concordent.
- Tâches 3 et 5 : la session ne connaît que le salon, la connexion du bot passe par `IVoiceLink`. L'état « en connexion » doit couvrir aussi cette première étape.
- Decision: pendant la connexion du bot, avant `BroadcastSession.StartAsync`, `BroadcastViewModel` montre lui-même `Connecting`, parce que DIS-02 veut que le bouton dise qu'on attend. If wrong: le bouton paraît inerte quelques secondes.
- Tâches 1 à 5, tests et fichiers : les tâches 1, 4 et 5 n'ont pas de couture, le plan le dit ; 2 et 3 testent ce qu'elles créent.
- Decision: la référence `InternalsVisibleTo("EssaiDiscord")` de la copie d'essai n'est pas reprise dans les correctifs, parce qu'elle ne servait qu'aux tests de l'essai. If wrong: rien.

## Tâches

- Task 1: réserves : licences de mlspp, nlohmann/json, de la bibliothèque TLS de `libdave.dll` et de Newtonsoft.Json absentes de `THIRD-PARTY-NOTICES.txt` ; SDK .NET 11 rc.3 seul installé ; installeur et MSIX non essayés (tâche 9).
- Decision: les notices tierces sont complétées à la tâche 9, avant toute version publique, parce que la tâche 1 n'en demandait que cinq et que rien n'est publié d'ici là. If wrong: licences incomplètes dans une version de test seulement.
- Task 1: fins de ligne contrôlées : le correctif 3288 en CRLF passe `git apply --check` comme en LF.
- Task 1: done (commits 9ccb0c5..9d0ce6b, 1 findings noted)
- Task 2: réserve : le masquage n'agit que sur les codes passés à SecretRedactor.Protect, à appeler avant tout usage d'un code (tâches 4 et 5).
- Task 2: minor: Judgment : la sûreté entre fils de `SecretRedactor` n'a pas de test, le code est correct à la lecture.
- Task 2: minor: Pre-existing : avertissement CsWinRT1032 dans `FeedbackDialogViewModel.cs`.
- Task 2: done (commits 9d0ce6b..b9c57de, 2 findings noted)
- Task 3: réserves : `Dropped` pendant la connexion est retenu jusqu'à `Live`, la liaison ne doit pas l'émettre pour un essai qui échoue (tâche 4) ; `StopAsync` sans délai maximal (tâche 8, fermeture) ; un abonné qui lève interrompt la session (tâche 5).
- Task 3: fix round 1/3 (3 handled, 0 open, commits ac64e2f..d63b067)
- Task 3: minor: Judgment : un abonné qui lève prive les suivants de la notification, sans trace. Un seul abonné est prévu (`BroadcastViewModel`).
- Task 3: done (commits b9c57de..d63b067, 1 findings noted)
- Task 4: réserves : aucune connexion réelle essayée (essai de la tranche par l'utilisateur) ; Discord.Net abandonne l'entrée au salon après 15 s, avant nos 30 s ; `SendAsync` échoue après 5 s d'attente ; un message Discord répété n'est journalisé qu'une fois.
- Decision: le filet `UnobservedTaskException` n'est pas filtré pour Discord.Net, parce que TRV-03 veut que ces tâches soient notées, et qu'un filtre pourrait cacher une vraie panne. If wrong: quelques lignes de bruit dans `crash.log` après un arrêt normal.
- Task 4: fix round 1/3 (2 handled, 0 open, commits e82bfa5..d7e8717)
- Task 4: minor: Nit : un délai dépassé dans le raccourci « même code » de `LoginAsync` n'est pas journalisé. Confié à la tâche 5.
- Task 4: done (commits d63b067..d7e8717, 1 findings noted)
- Task 5: réserve : le premier lancement de l'implémenteur a utilisé les vraies données de l'appli (lecture du stockage sécurisé, aucun code trouvé ; `preferences.dat` réécrit ; base inchangée). À dire à l'utilisateur.
- Task 5: réserve : retour inexpliqué à l'onglet Campagnes, deux fois, autour de la fermeture d'une boîte ; non reproduit ensuite. À surveiller à l'essai.
- Task 5: réserve : `BroadcastSession` avale la cause d'une capture ou d'un envoi en échec. À corriger dans la tranche : sans la cause, un essai raté avec un vrai bot ne se diagnostique pas.
- Task 5: réserve : fichiers hors du tableau du plan (`FaIconButtonView`, `PromptDialog`, `BaseViewModel`, `stryker-config.json`), acceptés : les deux premiers viennent du brief, le dernier d'un test existant.
- Task 5: minor: retour à l'onglet Campagnes : aucune navigation dans le diff, cause non établie. À surveiller à l'essai ; pour trancher, journaliser `Shell.Navigating`.
- Decision: le texte de l'échec d'entrée dans un salon cite les droits et la connexion, sans nouveau cas, parce que la cause exacte n'est pas distinguable sans changer l'interface. If wrong: un message moins précis.
- Task 5: note pour les tâches 7 et 8 : le constructeur de `BroadcastSession` a un paramètre facultatif `logError`, à garder et à relier à `CrashLogger.LogException`.
- Task 5: fix round 1/3 (3 handled, 0 open, commits 26cb0cd..9ad2a03)
- Task 5: done (commits d7e8717..9ad2a03, 1 findings noted)
- Tranche 1 : vérification complète verte (`scripts/check.sh --host --full`, 351 tests).

## Revue de la tranche

- Round 1 : Standards 4 Judgment, Spec 1 Important et 1 Pre-existing, Sécurité 1 Important. Niveau high.
- Décisions sur les Judgment : test d'absence et bloc de test répété, corrigés ; clés de message en `string?`, réglé par `StartOutcome` à la tâche 6.
- Dismissed: le vert `#7FD38B` répété, parce que le regrouper touche trois écrans hors de la tranche.
- Dismissed: Pre-existing CsWinRT1032 : avertissement déjà signalé par le compilateur, sans effet connu.
- Mutation désactivée dans ce projet, aucun rapport.
- Sécurité, contre-vérification : 1 constat Important confirmé (gravité moyenne), en correction.
- Task 5 : étape 5 (essai réel, contrôle Android) décochée dans le plan, elle n'est pas encore faite.
- Round 1, corrections : commits 31b4927 (salons visibles), 8e0b577 (commit de Discord.Net fixé), ba2e56e (tests). `scripts/check.sh --host` vert, 351 tests.
- Round 2 : 0 Important sur les trois axes, 1 Nit. Revue convergée en 2 tours, niveau high.
- Nit laissé à la tâche 8, qui change `RunAsync` : le commentaire de `BroadcastSessionTests.cs:76-77` n'est vrai que tant que `RunAsync` n'attend rien après la sortie du salon.
- Essai réel, à contrôler en plus : un salon privé pour le bot n'apparaît pas dans la liste.
- Contrôle Android sur l'émulateur `r8test` : mixeur avant et après la tranche, 0 pixel de différence hors barre d'état ; les trois boutons répondent sans plantage. Reste l'essai réel sur Windows.
- Essai réel sur Windows par l'utilisateur, le 2027-01-02 : « Oui, ça marche ». Pas de détail donné sur le salon privé ni sur le retour à l'onglet Campagnes.
Slice 1: merged, 2 review rounds, level high
- CI de la PR 83 rouge, « Build Windows » en Debug : le paquet libdave ajoute ses fichiers Linux et macOS avec un chemin `\\` que makepri refuse. Reproduit sur une copie propre, invisible dans un dossier déjà compilé et en Release. Correction confiée à l'implémenteur. Leçon : essayer la commande de la CI depuis une copie propre quand une tâche ajoute un paquet natif.
- Correction CI : c1d79f3, Debug vert sur une copie propre, sorties Release, installeur et MSIX contrôlées.
