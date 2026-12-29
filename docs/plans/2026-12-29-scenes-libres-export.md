# Export des scènes libres : plan d'implémentation

> **Exécution :** `izanagi:task-loop` exécute ce plan tranche par tranche. Les étapes sont des cases à cocher (`- [ ]`).

**But :** exporter et importer les scènes libres, dans la sauvegarde complète et par un niveau d'export qui leur est propre.

**Architecture :** le manifeste du pack gagne une liste `FreeScenes`, à côté des campagnes. `SceneDataService` dit quelles scènes libres sont exportables ; `ImportExportService` les écrit et les relit avec le même code de canaux que les scènes de campagne. L'écran Import / Export gagne un niveau et une ligne de choix.

**Pile :** .NET 10, `Resonance.Core` (net10.0, sqlite-net, System.Text.Json), xUnit 2.9.3 dans `Resonance.Tests`, MAUI et CommunityToolkit.Mvvm pour l'écran.

**Spec :** `docs/specs/2026-12-02-resonance-design.md`, décisions D7 à D11, règles IOX-02, IOX-04, IOX-08, IOX-10, IOX-13, IOX-14 et IOX-17 à IOX-21.

## Coutures

- `SceneDataService.CreateFreeSceneAsync` (unitaire) : la place d'une nouvelle scène libre dans la liste.
- `SceneDataService.GetExportableFreeScenesAsync` (unitaire) : les scènes libres proposées à l'export.
- `ImportExportService.ExportAsync` (unitaire) : le manifeste écrit et les pistes du pack.
- `ImportExportService.ImportAsync` (unitaire) : ce qui est en base après l'import, et les compteurs du bilan.

## Contraintes globales

- `ImportExportService.FormatVersion` reste à 1 (D10).
- L'import ne remplace et ne supprime jamais rien (IOX-08).
- Ni l'export ni l'import ne créent la scène libre par défaut : ils n'appellent ni `GetFreeScenesAsync` ni `GetOrCreateOrphanSceneAsync`.
- `Resonance.Core/Data/*` (chemin sensible) n'est pas modifié : `SceneEntity` porte déjà `Icon` et `IsFavorite`.
- `Resonance.Core` ne contient aucun texte localisé. Tout texte d'écran nouveau ou changé l'est dans `AppStrings.resx` et `AppStrings.en.resx`.
- Vocabulaire de `CONTEXT.md` : scène libre, favorite, canal, piste, pack.
- Vérification : `scripts/check.sh`. Test manuel : `dotnet build Resonance/Resonance.csproj -f net10.0-android -t:Run`.
- Pas de couche fonctionnelle dans `harness.md` : aucune tranche n'a de ligne **Acceptation**.

## Points de revue

- Pack d'avant ce jalon, sans `FreeScenes` dans le manifeste : il s'importe comme avant, sans scène libre (tâche 3).
- Import après des suppressions de scènes libres : les scènes importées arrivent bien en dernier, dans l'ordre du pack (tâches 1 et 3).
- Piste d'une scène libre rejetée à l'import : le canal saute, la scène reste (tâche 3).
- Scène libre par défaut, jamais renommée mais avec des canaux : elle est exportée (tâche 1).
- Export d'une seule scène : ni les autres scènes ni leurs pistes ne sont dans le pack (tâche 4).

---

## Tranche 1 : la sauvegarde complète rend les scènes libres

**À essayer :** créer deux scènes libres avec des sons, dont une favorite, faire une sauvegarde complète, effacer les données de l'appli, importer le fichier : les deux scènes reviennent avec leur icône, leur étoile et leurs canaux, et le bilan les compte.

**Risque :** élevé (données de l'utilisateur, et format de fichier qu'on ne peut plus reprendre une fois diffusé).

### Tâche 1 : place et choix des scènes libres

**Coutures :** `SceneDataService.CreateFreeSceneAsync`, `SceneDataService.GetExportableFreeScenesAsync`.

**Fichiers :**
- Modifier : `Resonance.Core/Services/SceneDataService.cs` (classe et interface `ISceneDataService`)
- Modifier : `Resonance.Tests/ImportExportServiceTests.cs` (`CancellingSceneDataService` délègue la nouvelle méthode)
- Test : `Resonance.Tests/DataServiceTests.cs`

**Interfaces :**
- Produit : `Task<List<Scene>> GetExportableFreeScenesAsync()` dans `ISceneDataService` : les scènes libres, dans leur ordre, sans la scène par défaut intacte (`Title == FreeformDefaultTitle` et aucun canal). Ne crée aucune scène.
- Produit : `CreateFreeSceneAsync(string title, string icon, bool isFavorite)`, signature inchangée, place la scène à la plus grande `Position` des scènes libres plus un, ou à 0 s'il n'y en a aucune.

- [x] **Étape 1 : écrire les tests** :
  - `CreateFreeScene_AfterDeletions_IsStillLast` : créer `A`, `B`, `C`, `D`, supprimer `A` et `B`, créer `E` ; `GetFreeScenesAsync` rend les titres `C, D, E`.
  - `GetExportableFreeScenes_SkipsTheUntouchedDefaultScene` : `GetFreeScenesAsync()` (crée la scène par défaut), puis créer `Taverne`, sans canal ; le résultat est `Taverne` seule.
  - `GetExportableFreeScenes_KeepsTheDefaultScene_OnceItHasAChannel` : même départ, avec un canal dans la scène par défaut ; le résultat a pour titres `SceneDataService.FreeformDefaultTitle, "Taverne"`.
  - `GetExportableFreeScenes_CreatesNothing` : base vierge ; résultat vide, et `GetScenesAsync(SceneDataService.OrphanSceneSessionId)` vide aussi.
- [x] **Étape 2 : lancer** `dotnet test Resonance.Tests/Resonance.Tests.csproj --filter "FullyQualifiedName~FreeScene"` — attendu : échec de compilation, `GetExportableFreeScenesAsync` introuvable. Une fois la méthode écrite, `CreateFreeScene_AfterDeletions_IsStillLast` échoue encore avec `C, E, D`.
- [x] **Étape 3 : écrire `GetExportableFreeScenesAsync` et corriger la position dans `CreateFreeSceneAsync`.**
- [x] **Étape 4 : relancer** — attendu : tous réussis.
- [x] **Étape 5 : commiter.**

### Tâche 2 : la sauvegarde complète écrit les scènes libres

**Coutures :** `ImportExportService.ExportAsync`.

**Fichiers :**
- Modifier : `Resonance.Core/Models/ImportExport/ImportExportManifest.cs`
- Modifier : `Resonance.Core/Services/ImportExportService.cs` (`ExportAsync`, `BuildCampaignExportAsync`)
- Test : `Resonance.Tests/ImportExportServiceTests.cs`

**Interfaces :**
- Consomme : `ISceneDataService.GetExportableFreeScenesAsync()` (tâche 1).
- Produit : `public class FreeSceneExport : SceneExport { public string Icon { get; set; } = string.Empty; public bool IsFavorite { get; set; } }` et `public List<FreeSceneExport> FreeScenes { get; set; } = new();` dans `ExportManifest`.

- [x] **Étape 1 : écrire les tests** (aides existantes : `ImportExportTestContext`, `AddTrackAsync`, `ReadManifestAsync`) :
  - `FullBackup_WritesFreeScenes_WithIconFavoriteAndChannels` : scène libre `Taverne`, icône `tavern`, favorite, avec un canal de réglages `Volume = 0.4`, `Position = 0`, `AutoPlay = true`, `IsLooping = false`, `FadeIn = true`, `FadeOut = true`, `IsOneShot = true`. Le manifeste a `FormatVersion == 1` et une seule `FreeScenes`, avec chacune de ces valeurs et le `TrackId` de la piste.
  - `FullBackup_LeavesOutTheUntouchedDefaultScene` : base où `GetFreeScenesAsync()` a créé la scène par défaut ; `FreeScenes` est vide.
  - `StructureWithChannels_DoesNotContainFreeScenes` : une campagne et une scène libre avec canal ; `FreeScenes` est vide et la piste de la scène libre n'est pas dans `Tracks`.
- [x] **Étape 2 : lancer** `dotnet test Resonance.Tests/Resonance.Tests.csproj --filter "FullyQualifiedName~ImportExportServiceTests"` — attendu : échec de compilation, `FreeScenes` introuvable.
- [x] **Étape 3 : extraire la lecture des canaux** de `BuildCampaignExportAsync` dans `private async Task<List<SceneTrackExport>> BuildSceneTrackExportsAsync(int sceneId, HashSet<int> trackIdsToInclude)`, puis remplir `manifest.FreeScenes` au niveau `FullBackup`, après les campagnes, en contrôlant l'annulation à chaque scène.
- [x] **Étape 4 : relancer** — attendu : tous réussis.
- [x] **Étape 5 : commiter.**

### Tâche 3 : l'import crée les scènes libres et le bilan les compte

**Coutures :** `ImportExportService.ImportAsync`.

**Fichiers :**
- Modifier : `Resonance.Core/Services/ImportExportService.cs` (`ImportAsync`)
- Modifier : `Resonance.Core/Models/ImportExport/ImportExportRequestTypes.cs` (`ImportResult`)
- Modifier : `Resonance/Features/ImportExport/ImportExportViewModel.cs` (bilan dans `Import`)
- Modifier : `Resonance/Strings/AppStrings.resx`, `Resonance/Strings/AppStrings.en.resx`
- Modifier : `docs/specs/2026-12-02-resonance-couverture.md` (IOX-08, IOX-10, IOX-13, IOX-17, IOX-19, IOX-21 et le bilan)
- Test : `Resonance.Tests/ImportExportServiceTests.cs`

**Interfaces :**
- Consomme : `ExportManifest.FreeScenes`, `FreeSceneExport` (tâche 2) ; `CreateFreeSceneAsync` (tâche 1).
- Produit : `public int FreeScenesImported { get; set; }` dans `ImportResult`.
- Produit : clé de texte `ImportExportFreeScenesSummary`, « {0} scène(s) libre(s) importée(s). » et « {0} free scene(s) imported. »

- [x] **Étape 1 : écrire les tests** :
  - `ExportImport_FullBackup_RestoresFreeScenes` : reprendre la scène `Taverne` de la tâche 2 dans une base vierge ; titre, icône, favorite et chacun des réglages du canal sont identiques, `FreeScenesImported == 1`, et `GetScenesAsync(SceneDataService.OrphanSceneSessionId)` rend une seule scène.
  - `Import_FreeScenes_AreAddedAfterTheExistingOnes_InPackOrder` : pack avec `A` puis `B` ; la base d'arrivée a `X`, `Y`, `Z` et on a supprimé `X` et `Y` ; après l'import les titres sont `Z, A, B`.
  - `Import_FreeSceneTwice_CreatesACopy` : le même pack importé deux fois donne `A, B, A, B`.
  - `Import_FreeSceneWithARejectedTrack_KeepsTheSceneWithoutTheChannel` : manifeste signé par `SignedArchive`, une piste sans entrée audio ; la scène existe, sans canal, et `TracksRejectedMissingEntry == 1`.
  - `Import_PackFromBeforeFreeScenes_StillWorks` : manifeste JSON signé sans la propriété `FreeScenes`, avec une campagne ; `CampaignsImported == 1`, `FreeScenesImported == 0`, aucune scène libre en base.
- [x] **Étape 2 : lancer** la même commande qu'à la tâche 2 — attendu : échec de compilation, `FreeScenesImported` introuvable.
- [x] **Étape 3 : créer les scènes libres dans `ImportAsync`**, après les campagnes et avant les canaux, par `CreateFreeSceneAsync` ; ajouter chacune à `sceneLinks` pour que `ImportSceneTracksAsync` pose ses canaux ; contrôler l'annulation à chaque scène.
- [x] **Étape 4 : relancer** — attendu : tous réussis.
- [x] **Étape 5 : compléter le bilan** : si `FreeScenesImported > 0`, ajouter une ligne `ImportExportFreeScenesSummary` juste après `ImportExportImportSummary`.
- [x] **Étape 6 : mettre à jour l'annexe de couverture**, avec « (en partie : …) » pour ce qu'aucune assertion n'observe : l'affichage du bilan pour IOX-13, l'appli ancienne pour IOX-21.
- [x] **Étape 7 : lancer `scripts/check.sh --host`** — attendu : `tout passe`.
- [x] **Étape 8 : commiter.**

## Tranche 2 : exporter ses scènes libres seules

**À essayer :** dans Import / Export, choisir le niveau « Scènes libres », garder « Toutes » ou prendre une seule scène, exporter, puis importer le fichier : seules les scènes choisies arrivent. Sans scène libre à exporter, un message le dit et aucun fichier n'est demandé.

**Risque :** normal.

### Tâche 4 : le niveau « Scènes libres »

**Coutures :** `ImportExportService.ExportAsync`, `ImportExportService.ImportAsync`.

**Fichiers :**
- Modifier : `Resonance.Core/Models/ImportExport/ImportExportRequestTypes.cs` (`ExportLevel`, `ExportRequest`)
- Modifier : `Resonance.Core/Services/ImportExportService.cs` (`ExportAsync`, `ValidateManifest`)
- Test : `Resonance.Tests/ImportExportServiceTests.cs`

**Interfaces :**
- Consomme : `GetExportableFreeScenesAsync()` (tâche 1), `ExportManifest.FreeScenes` (tâche 2), `ImportResult.FreeScenesImported` (tâche 3).
- Produit : `ExportLevel.FreeScenes = 5` et `public int? FreeSceneId { get; set; }` dans `ExportRequest` (`null` : toutes ; lu à ce seul niveau).
- Produit : `ExportAsync` lève `InvalidOperationException` à ce niveau quand il n'y a aucune scène à exporter ou que `FreeSceneId` n'est pas exportable.

- [ ] **Étape 1 : écrire les tests** :
  - `ExportImport_AllFreeScenes_LeavesOutCampaignsAndUnusedTracks` : une campagne, deux scènes libres `A` et `B` avec chacune sa piste, une piste inutilisée ; après import : `FreeScenesImported == 2`, `CampaignsImported == 0`, `TracksCopied == 2`.
  - `Export_OneFreeScene_ContainsOnlyItAndItsTracks` : même source, `FreeSceneId` de `B` ; le manifeste n'a que la scène `B` et sa piste.
  - `Export_FreeScenes_WithNothingToExport_Throws` : base avec la seule scène par défaut intacte, puis `FreeSceneId = 999` avec une scène `A` ; `InvalidOperationException` dans les deux cas.
  - `Import_RejectsAnInconsistentManifest` : le cas `level5` devient `level6` (`ExportLevel = 6`).
  - `Import_AcceptsTheBoundaryExportLevels` : la borne `4` devient `5`.
  - `Export_StopsWhenCancelled` : ajouter `[InlineData(ExportLevel.FreeScenes)]` et une scène libre `A` à la source du test.
- [ ] **Étape 2 : lancer** `dotnet test Resonance.Tests/Resonance.Tests.csproj --filter "FullyQualifiedName~ImportExportServiceTests"` — attendu : échec de compilation, `ExportLevel.FreeScenes` introuvable.
- [ ] **Étape 3 : écrire le niveau dans `ExportAsync`** et accepter 1 à 5 dans `ValidateManifest`.
- [ ] **Étape 4 : relancer** — attendu : tous réussis.
- [ ] **Étape 5 : commiter.**

### Tâche 5 : l'écran d'export

**Coutures :** aucune nouvelle (écran, vérifié à la main).

**Fichiers :**
- Modifier : `Resonance/Features/ImportExport/ImportExportViewModel.cs`, `Resonance/Features/ImportExport/ImportExportPage.xaml`
- Modifier : `Resonance/Strings/AppStrings.resx`, `Resonance/Strings/AppStrings.en.resx`
- Modifier : `docs/specs/2026-12-02-resonance-couverture.md` (IOX-02, IOX-18 et le bilan)

**Interfaces :**
- Consomme : `ExportLevel.FreeScenes`, `ExportRequest.FreeSceneId` (tâche 4) ; `GetExportableFreeScenesAsync()` (tâche 1) ; `FreeSceneItem.DisplayTitleOf(Scene)` pour tout nom de scène affiché.
- Produit, dans le ViewModel : `SelectFreeSceneCommand`, `bool RequiresFreeSceneSelection`, `string SelectedFreeSceneLabel`.

- [ ] **Étape 1 : ajouter les textes** (français, puis anglais) :
  - `ImportExportLevel5` : « Scènes libres (avec l'audio) » ; “Free scenes (with audio)”.
  - `ImportExportFreeSceneLabel` : « Scènes » ; “Scenes”.
  - `ImportExportFreeSceneTitle` : « Choisir les scènes libres » ; “Choose free scenes”.
  - `ImportExportAllFreeScenes` : « Toutes » ; “All”.
  - `ImportExportNoFreeScenes` : « Aucune scène libre à exporter. » ; “No free scene to export.”
- [ ] **Étape 2 : corriger les textes qui énumèrent les niveaux** :
  - `ImportExportInfoBody`, `ImportExportInfoExport` et `ImportExportSettingsDesc` citent aussi les scènes libres.
  - `TourExportLevelBody` décrit le nouveau niveau, entre « Structure + canaux » et « Bibliothèque audio seule ».
  - `TourExportCampaignBody` dit que la ligne propose les scènes libres au niveau « Scènes libres », et qu'elle disparaît pour la bibliothèque seule et la sauvegarde complète.
- [ ] **Étape 3 : ajouter le niveau à `SelectLevel`**, entre `StructureWithChannels` et `AudioLibraryOnly`, et à `LevelLabel`.
- [ ] **Étape 4 : ajouter la ligne « Scènes »** à la page, sur le modèle de la ligne « Campagne », visible quand `RequiresFreeSceneSelection`. Un toucher ouvre la liste « Toutes » puis chaque scène exportable ; le choix se fait par position. Sans scène exportable, il affiche `ImportExportNoFreeScenes`. Si la scène choisie n'est plus exportable quand la page se recharge, le choix revient à « Toutes ».
- [ ] **Étape 5 : dans `Export`**, au niveau `FreeScenes`, relire les scènes exportables avant d'ouvrir la fenêtre de progression ; s'il n'y en a aucune, afficher `ImportExportNoFreeScenes` et s'arrêter. Passer `FreeSceneId`. Nom de base du fichier : `FreeScenes` pour toutes, `<nom affiché>-FreeScene` pour une seule.
- [ ] **Étape 6 : mettre à jour l'annexe de couverture** : IOX-18 est « (en partie : le choix par défaut, le message et l'absence de fichier ne sont pas observés) ».
- [ ] **Étape 7 : lancer `scripts/check.sh --host`** — attendu : `tout passe`.
- [ ] **Étape 8 : commiter.**
