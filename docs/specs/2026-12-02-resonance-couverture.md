# Resonance : couverture des règles par les tests

Cette annexe relie chaque règle de la spec (`docs/specs/2026-12-02-resonance-design.md`) aux tests de `Resonance.Tests` qui l'observent ; chaque jalon qui ajoute ou retire un test la tient à jour. Un test est cité quand une de ses assertions observe la règle ; une règle que ses tests n'observent qu'en partie est marquée « (en partie : …) », avec ce qui n'est pas observé. Ce que la règle dit de la seule disposition à l'écran (quel écran, quel contrôle) ne compte pas ; un affichage conditionnel, une confirmation, un message ou un délai compte. « spec seule » veut dire qu'aucun test ne l'observe et que seule la spec la protège.

## Mixeur (`MIX`)

| Règle | Tests |
|---|---|
| MIX-01 | spec seule |
| MIX-02 | spec seule |
| MIX-03 | spec seule |
| MIX-04 | spec seule |
| MIX-05 | `SceneNavigatorTests.Next_InsideTheChapter_GoesToTheNextScene`, `SceneNavigatorTests.Previous_InsideTheChapter_GoesToThePreviousScene`, `SceneNavigatorTests.Next_OnTheLastScene_GoesToTheFirstSceneOfTheNextChapter`, `SceneNavigatorTests.Previous_OnTheFirstScene_GoesToTheLastSceneOfThePreviousChapter`, `SceneNavigatorTests.Next_WhenTheNextChapterIsEmpty_GoesNowhere`, `SceneNavigatorTests.Previous_WithoutAPreviousChapter_GoesNowhere`, `SceneNavigatorTests.EmptyChapter_FallsThroughToTheNeighbourChapter`, `SceneNavigatorTests.NoSelectedScene_NextGoesToTheFirstScene_PreviousToThePreviousChapter` (en partie : le passage du mixeur au chapitre voisin et le choix de sa première ou dernière scène ne sont pas observés, ni le masquage de la flèche) |
| MIX-06 | spec seule |
| MIX-07 | spec seule |
| MIX-08 | spec seule |
| MIX-09 | spec seule |
| MIX-10 | spec seule |
| MIX-11 | `ChannelStripViewModelTests.OneShot_RestartsFromTheBeginningOnEveryTap_WithoutPausing`, `ChannelStripViewModelTests.OneShot_NeverLoops_AndLoopingComesBackWhenItIsTurnedOff`, `DataServiceTests.GetSceneTrackKindCounts_SplitsLoopsAndOneShots` (en partie : la répartition entre les tranches et les pads n'est pas observée) |
| MIX-12 | spec seule |
| MIX-13 | spec seule |
| MIX-14 | `ChannelRulesTests.ChannelRules_CanReorder_OnlyWithinAFamily`, `DataServiceTests.ReorderSceneTracks_ChangesLoadOrder` |
| MIX-15 | spec seule |
| MIX-16 | spec seule |
| MIX-17 | `DataServiceTests.UpdateSceneTrack_PersistsEverySetting` |
| MIX-18 | spec seule |
| MIX-19 | `DataServiceTests.UpdateSceneTrackSettings_PersistsSettings_ButPreservesAutoPlay` |
| MIX-20 | `ChannelStripViewModelTests.Mute_DuringAFade_IsPickedUpByTheNextSteps` |
| MIX-21 | spec seule |
| MIX-22 | spec seule |
| MIX-23 | spec seule |
| MIX-24 | spec seule |
| MIX-25 | spec seule |
| MIX-26 | `DataServiceTests.CreateFreeScene_KeepsIconAndFavorite_AndGoesLast`, `DataServiceTests.SaveScene_PersistsFavoriteAndIconChanges` |
| MIX-27 | spec seule |
| MIX-28 | spec seule |
| MIX-29 | spec seule |
| MIX-30 | spec seule |
| MIX-31 | spec seule |
| MIX-32 | spec seule |
| MIX-33 | `ChannelStripViewModelTests.Mute_SilencesThePlayer_WithoutStoppingIt_ThenRestoresTheVolume`, `ChannelStripViewModelTests.Mute_StaysSilentThroughVolumeChanges_PlayAndNewPlayers` |

## Campagnes (`CAM`)

| Règle | Tests |
|---|---|
| CAM-01 | spec seule |
| CAM-02 | spec seule |
| CAM-03 | spec seule |
| CAM-04 | spec seule |
| CAM-05 | `CampaignRulesTests.DefaultCreateLevel_FollowsTheSelectedRow` (en partie : le pré-remplissage du parent et le fait que le type et le parent restent modifiables ne sont pas observés) |
| CAM-06 | `CampaignRulesTests.CleanName_TrimsAndCapitalizes`, `CampaignRulesTests.CleanName_Blank_IsNull` |
| CAM-07 | spec seule |
| CAM-08 | spec seule |
| CAM-09 | `DataServiceTests.DeleteScene_CascadesToSceneTracks`, `DataServiceTests.DeleteSession_CascadesToScenesAndSceneTracks`, `DataServiceTests.DeleteCampaign_CascadesToSessionsScenesAndSceneTracks_WithoutTouchingOthers`, `DataServiceTests.DeleteCampaign_SessionAndScene_RemoveTheItemItself` (en partie : la confirmation n'est pas observée) |
| CAM-10 | `CampaignRulesTests.CanReorder_OnlyBetweenSiblings`, `DataServiceTests.ReorderScenes_AssignsPositionsInGivenOrder_AndSkipsUnknownIds` (en partie : l'enregistrement de l'ordre n'est observé que pour les scènes, et l'absence de message n'est pas observée) |
| CAM-11 | spec seule |
| CAM-12 | spec seule |
| CAM-13 | spec seule |
| CAM-14 | spec seule |

## Bibliothèque (`BIB`)

| Règle | Tests |
|---|---|
| BIB-01 | spec seule |
| BIB-02 | spec seule |
| BIB-03 | spec seule |
| BIB-04 | `DataServiceTests.GetItemsPage_OrdersByCategory_ThenByInsertion` |
| BIB-05 | `DataServiceTests.GetItemsPage_PaginatesAndFiltersByCategory` (en partie : la taille de page de 15 et le chargement automatique sur Windows ne sont pas observés) |
| BIB-06 | spec seule |
| BIB-07 | spec seule |
| BIB-08 | spec seule |
| BIB-09 | `DataServiceTests.Search_FindsTracksByPartOfTheirTitle_IgnoringCase_AndCombinesWithTheCategory`, `DataServiceTests.Search_IgnoresAccentsAndCase`, `DataServiceTests.Search_FollowsARenamedTrack`, `DataServiceTests.Search_WithBlankText_ReturnsEverything`, `TextSearchTests.Normalize_LowersAndRemovesAccentsAndLigatures`, `TextSearchTests.Normalize_BlankText_IsEmpty` (en partie : le délai de 300 ms n'est pas observé) |
| BIB-10 | spec seule |
| BIB-11 | spec seule |
| BIB-12 | spec seule |
| BIB-13 | `TrackTagHelperTests.ExtractTitle_UsesArtistAndTitle_WhenBothPresent`, `TrackTagHelperTests.ExtractTitle_UsesTitleOnly_WhenArtistMissing`, `TrackTagHelperTests.ExtractTitle_FallsBackToFileName_WhenNoTitleTag`, `TrackTagHelperTests.ExtractTitle_TrimsWhitespace` (en partie : la durée et la pochette ne sont pas observées) |
| BIB-14 | `DataServiceTests.FindTrackByHash_FindsDuplicate_ButExcludesSelf`, `TrackTagHelperTests.ComputeSha256_IsStableForIdenticalContent_AndDiffersOtherwise` (en partie : la réutilisation du fichier et de la pochette déjà stockés n'est pas observée) |
| BIB-15 | spec seule |
| BIB-16 | spec seule |
| BIB-17 | spec seule |
| BIB-18 | spec seule |
| BIB-19 | `LibraryMultiSelectionTests.CheckingItem_UpdatesSelectedCountAndSelectedIds`, `LibraryMultiSelectionTests.UncheckingItem_RemovesFromSelection` (en partie : l'entrée en mode sélection n'est pas observée) |
| BIB-20 | `LibraryMultiSelectionTests.Track_SyncsInitialIsSelected_FromPriorSelection`, `LibraryMultiSelectionTests.SelectIds_MarksOnlyLoadedMatchingItemsAsSelected`, `LibraryMultiSelectionTests.ContainsAll_TrueOnlyWhenEveryIdIsSelected`, `LibraryMultiSelectionTests.DeselectAll_ClearsSelectionAndUnchecksLoadedItems`, `DataServiceTests.GetItemIds_FiltersTracksByCategory` (en partie : la bascule du second appui n'est pas observée, seulement les opérations qu'elle emploie) |
| BIB-21 | `LibraryMultiSelectionTests.Clear_ResetsCountButDoesNotUncheckLoadedItems` (en partie : seul `Clear` est observé, ni son déclenchement par le filtre ou la recherche, ni la sortie par la croix) |
| BIB-22 | spec seule |
| BIB-23 | `DataServiceTests.DeleteItems_RemovesTracks_AndTheirSceneLinks`, `DataServiceTests.DeleteLibraryItem_Track_RemovesItsSceneLinks_ButNotOtherTracksLinks`, `DataServiceTests.DeleteItems_RemovesTheSceneLinksOfDeletedTracks_FromTheDatabase`, `DataServiceTests.GetSceneTracks_SkipsTracksDeletedFromLibrary` (en partie : le retrait du mixeur n'est pas observé) |
| BIB-24 | `DataServiceTests.GetAllReferencedFilePaths_KeepsSharedFile_ButDropsPathOnlyUsedByDeletedTrack`, `DataServiceTests.GetAllReferencedFilePaths_IncludesTrackFilePathsAndImagePaths` (en partie : seule la liste des chemins encore utilisés est observée, pas l'effacement du disque) |
| BIB-25 | `DataServiceTests.EnsureCategory_IsIdempotent`, `DataServiceTests.EnsureCategory_WithBlankName_CreatesNothing`, `DataServiceTests.RenameCategory_ToNewName_RenamesInPlace_AndRetagsOnlyItsTracks`, `DataServiceTests.RenameCategory_UnknownName_ChangesNothing`, `DataServiceTests.DeleteCategory_DetachesTracks_WithoutDeletingThem` |
| BIB-26 | spec seule |
| BIB-27 | `DataServiceTests.RenameCategory_RetagsTracks_AndMergesIntoExistingTarget` |
| BIB-28 | `DataServiceTests.DeleteCategory_DetachesTracks_WithoutDeletingThem`, `DataServiceTests.DeleteCategory_LeavesTracksOfOtherCategoriesAlone` |

## Import et export (`IOX`)

| Règle | Tests |
|---|---|
| IOX-01 | `ImportExportServiceTests.Export_ComputesTheHashOfTracksSavedWithoutOne`, `ImportExportServiceTests.Import_RejectsManifestTamperedAfterSigning`, `ImportExportServiceTests.ExportImport_StructureWithChannels_DifferentLibrary_CopiesFile_AndDedupsOnReimport` |
| IOX-02 | `ImportExportServiceTests.ExportImport_StructureOnly_RecreatesHierarchy_WithoutTouchingAudio`, `ImportExportServiceTests.ExportImport_StructureWithChannels_SameLibrary_ReusesExistingTrackByHash`, `ImportExportServiceTests.ExportImport_StructureWithChannels_DifferentLibrary_CopiesFile_AndDedupsOnReimport`, `ImportExportServiceTests.ExportImport_AudioLibraryOnly_ImportsAllTracks_WithoutCampaigns`, `ImportExportServiceTests.ExportImport_FullBackup_IncludesAllCampaignsAndLibrary`, `ImportExportServiceTests.FullBackup_KeepsChannels_AndUnusedTracks`, `ImportExportServiceTests.Import_AcceptsTheBoundaryExportLevels`, `ImportExportServiceTests.FullBackup_WritesFreeScenes_WithIconFavoriteAndChannels`, `ImportExportServiceTests.OtherLevels_ContainOnlyTheirOwnContent`, `ImportExportServiceTests.ExportImport_AllFreeScenes_LeavesOutCampaignsAndUnusedTracks`, `ImportExportServiceTests.Export_OneFreeScene_ContainsOnlyItAndItsTracks` |
| IOX-03 | spec seule |
| IOX-04 | spec seule |
| IOX-05 | `ImportExportServiceTests.Export_ReportsProgressPerTrack`, `ImportExportServiceTests.Export_StopsWhenCancelled` (en partie : le choix de l'emplacement n'est pas observé) |
| IOX-06 | `ImportExportServiceTests.Export_SkipsTracksWhoseFileIsGone_AndImportDropsTheirChannels` (en partie : l'absence de message n'est pas observée) |
| IOX-07 | `ImportExportServiceTests.Import_RejectsEntryWithPathOutsideExpectedLayout`, `ImportExportServiceTests.Import_RejectsAnUnexpectedEntry_EvenInAValidlySignedArchive`, `ImportExportServiceTests.Import_RejectsEntryExceedingSizeCap`, `ImportExportServiceTests.Import_RejectsManifestTamperedAfterSigning`, `ImportExportServiceTests.Import_RejectsManifestWithUnsupportedFormatVersion`, `ImportExportServiceTests.Import_RejectsAnInconsistentManifest` (en partie : le plafond total de 20 Go, la signature absente et le message ne sont pas observés) |
| IOX-08 | `ImportExportServiceTests.ExportImport_StructureOnly_RecreatesHierarchy_WithoutTouchingAudio`, `ImportExportServiceTests.ExportImport_StructureWithChannels_DifferentLibrary_CopiesFile_AndDedupsOnReimport`, `SamplePackTests.Import_BothSamplePacks_SharesTracks_ButDuplicatesCampaign`, `ImportExportServiceTests.Import_FreeScenes_AreAddedAfterTheExistingOnes_InPackOrder`, `ImportExportServiceTests.Import_FreeSceneTwice_CreatesACopy` |
| IOX-09 | `ImportExportServiceTests.ExportImport_StructureWithChannels_SameLibrary_ReusesExistingTrackByHash`, `ImportExportServiceTests.ExportImport_StructureWithChannels_DifferentLibrary_CopiesFile_AndDedupsOnReimport`, `SamplePackTests.Import_BothSamplePacks_SharesTracks_ButDuplicatesCampaign` |
| IOX-10 | `ImportExportServiceTests.Import_RejectsTrackWhoseContentDoesNotMatchDeclaredHash`, `ImportExportServiceTests.Import_CountsAHashMismatchAsSuch`, `ImportExportServiceTests.Import_CountsAMissingAudioEntry_AndKeepsTheRest`, `ImportExportServiceTests.Import_RejectsAFileThatIsNotAudio_AndDeletesIt`, `ImportExportServiceTests.Export_SkipsTracksWhoseFileIsGone_AndImportDropsTheirChannels`, `TrackTagHelperTests.IsDecodableAudio_ReturnsFalse_ForNonAudioFile`, `TrackTagHelperTests.IsDecodableAudio_ReturnsTrue_ForValidAudioFile`, `ImportExportServiceTests.Import_FreeSceneWithARejectedTrack_KeepsTheSceneWithoutTheChannel` |
| IOX-11 | `ImportExportServiceTests.ExportImport_AudioLibraryOnly_RegistersCustomTrackCategory` |
| IOX-12 | `ImportExportServiceTests.Import_PackFromBeforeSpellsWereRemoved_IgnoresSpellsAndTheirCategories` |
| IOX-13 | `ImportExportServiceTests.Import_ReportsExtractionThenVerificationProgress_AndMeasuresDurations`, `ImportExportServiceTests.Import_CountsAHashMismatchAsSuch`, `ImportExportServiceTests.Import_CountsAMissingAudioEntry_AndKeepsTheRest`, `ImportExportServiceTests.Import_RejectsAFileThatIsNotAudio_AndDeletesIt`, `ImportExportServiceTests.Import_CleansUpCopiedFile_WhenPersistingTrackFails`, `ImportExportServiceTests.ExportImport_FullBackup_RestoresFreeScenes`, `ImportExportServiceTests.Import_PackFromBeforeFreeScenes_StillWorks` (en partie : l'affichage du bilan, dont la ligne des scènes libres montrée seulement s'il y en a, et la durée de vérification ne sont pas observés) |
| IOX-14 | `ImportExportServiceTests.Import_CancelledWhileCreatingCampaigns_KeepsTracksAndTheFirstCampaign`, `ImportExportServiceTests.Import_CancelledWhileCreatingFreeScenes_KeepsTheFirstOne` (en partie : le rafraîchissement des listes et l'absence de bilan ne sont pas observés) |
| IOX-15 | `SamplePackTests.Import_SamplePack_CreatesOneCampaignWithPlayableScenes` (en partie : l'anglais par défaut et les propositions à l'accueil et dans les Réglages ne sont pas observés) |
| IOX-16 | spec seule |
| IOX-17 | `DataServiceTests.GetExportableFreeScenes_SkipsTheUntouchedDefaultScene`, `DataServiceTests.GetExportableFreeScenes_KeepsTheDefaultScene_OnceItHasAChannel`, `DataServiceTests.GetExportableFreeScenes_SkipsTheDefaultScene_WhenOnlyItsIconWasEdited`, `DataServiceTests.GetExportableFreeScenes_KeepsTheEmptyDefaultScene_OnceRenamed`, `ImportExportServiceTests.FullBackup_LeavesOutTheUntouchedDefaultScene` (en partie : le titre que l'écran de modification enregistre et la présence dans le pack de la scène par défaut renommée mais vide ne sont pas observés) |
| IOX-18 | `ImportExportServiceTests.ExportImport_AllFreeScenes_LeavesOutCampaignsAndUnusedTracks`, `ImportExportServiceTests.Export_OneFreeScene_ContainsOnlyItAndItsTracks`, `ImportExportServiceTests.Export_FreeScenes_WithNothingToExport_Throws` (en partie : le choix par défaut, le message et l'absence de fichier ne sont pas observés) |
| IOX-19 | `ImportExportServiceTests.ExportImport_FullBackup_RestoresFreeScenes`, `ImportExportServiceTests.Import_FreeScenes_AreAddedAfterTheExistingOnes_InPackOrder`, `ImportExportServiceTests.Import_FreeSceneTwice_CreatesACopy` |
| IOX-20 | spec seule |
| IOX-21 | `ImportExportServiceTests.Import_PackFromBeforeFreeScenes_StillWorks` (en partie : le comportement d'une version antérieure de l'appli n'est pas observé) |

## Accueil et visites guidées (`ACC`)

| Règle | Tests |
|---|---|
| ACC-01 | spec seule |
| ACC-02 | spec seule |
| ACC-03 | spec seule |
| ACC-04 | spec seule |
| ACC-05 | spec seule |
| ACC-06 | spec seule |
| ACC-07 | spec seule |

## Réglages (`REG`)

| Règle | Tests |
|---|---|
| REG-01 | spec seule |
| REG-02 | spec seule |
| REG-03 | spec seule |
| REG-04 | spec seule |
| REG-05 | spec seule |
| REG-06 | `DataServiceTests.GetAllReferencedFilePaths_IncludesTrackFilePathsAndImagePaths` (en partie : le nettoyage lui-même, la confirmation et les messages ne sont pas observés) |
| REG-07 | `DataServiceTests.DeleteAllTracks_RemovesTracksAndSceneLinks_AndReturnsThem` (en partie : le refus pendant la lecture, les deux confirmations, le vidage du mixeur et le rechargement ne sont pas observés) |
| REG-08 | spec seule |
| REG-09 | spec seule |
| REG-10 | spec seule |
| REG-11 | spec seule |
| REG-12 | spec seule |
| REG-13 | spec seule |

## « Nous écrire » (`ECR`)

| Règle | Tests |
|---|---|
| ECR-01 | spec seule |
| ECR-02 | spec seule |
| ECR-03 | `FeedbackTests.Normalize_DropsWhereWhenKindDoesNotAskForIt` (en partie : seul l'abandon de la valeur hors traduction est observé, pas l'affichage du champ) |
| ECR-04 | `FeedbackTests.CanSend_NeedsSummaryAndDetails`, `FeedbackTests.CanSend_RejectsTooLongSummary`, `FeedbackTests.CanSend_RejectsTooLongDetails` (en partie : la limite de 200 pour « Où ? » n'est pas observée, et les deux autres le sont par les constantes, pas par 120 et 5 000) |
| ECR-05 | spec seule |
| ECR-06 | `FeedbackTests.Tail_KeepsLastLines` (en partie : `Tail` est observé sur 3 lignes, pas 40, et ni la case ni l'aperçu ne le sont) |
| ECR-07 | `FeedbackTests.SendAsync_PostsJsonWithAppKey` (en partie : le message de confirmation n'est pas observé) |
| ECR-08 | `FeedbackTests.Classify`, `FeedbackTests.SendAsync_NetworkFailure_IsRetry`, `FeedbackTests.Enqueue_RoundTripsAllFields` (en partie : l'avertissement et le formulaire resté ouvert ne sont pas observés) |
| ECR-09 | `FeedbackTests.Flush_SendsOldestFirst_AndEmptiesQueue`, `FeedbackTests.Flush_StopsAtFirstTransientFailure_AndKeepsTheRest`, `FeedbackTests.Flush_DeletesUnreadableFile` (en partie : le renvoi au lancement sans bloquer le démarrage n'est pas observé) |

## Diffusion Discord (`DIS`)

Règles à livrer par le jalon « diffusion Discord » : « à venir » veut dire qu'aucun test ne l'observe encore. Elles ne comptent pas dans le bilan.

| Règle | Tests |
|---|---|
| DIS-01 | à venir |
| DIS-02 | `BroadcastSessionTests.Start_GoesThroughConnectingThenLive`, `BroadcastSessionTests.Start_WhenJoinFails_ReturnsToStopped`, `BroadcastSessionTests.Stop_WhileConnecting_NeverGoesLive`, `BroadcastSessionTests.Stop_WhenLive_WaitsForTheChannelToBeLeft` (en partie : les trois états de la session sont observés, pas ce que le bouton en montre) |
| DIS-03 | à venir |
| DIS-04 | à venir |
| DIS-05 | à venir |
| DIS-06 | à venir |
| DIS-07 | à venir |
| DIS-08 | à venir |
| DIS-09 | à venir |
| DIS-10 | `BroadcastSessionTests.Dropped_StopsAndReports`, `BroadcastSessionTests.SendFails_CountsAsALostConnection` (en partie : seuls l'arrêt et le signal de la panne sont observés, ni les nouveaux essais pendant une minute, ni le message à l'utilisateur, ni le son de l'appareil) |
| DIS-11 | `BotSecretTests.ToString_HidesTheSecret`, `BotSecretTests.Redact_RemovesAProtectedSecret`, `BotSecretTests.Redact_RemovesEverySecretProtectedSoFar` (en partie : le code protégé sur l'appareil, son absence des packs et le passage de `crash.log` et de « Nous écrire » par ce masquage ne sont pas observés) |
| DIS-12 | à venir |
| DIS-13 | à venir |

## Transverses (`TRV`)

| Règle | Tests |
|---|---|
| TRV-01 | spec seule |
| TRV-02 | spec seule |
| TRV-03 | spec seule |
| TRV-04 | spec seule |

## Écarts connus (`ECA`)

| Règle | Tests |
|---|---|
| ECA-01 | retirée |
| ECA-02 | spec seule |
| ECA-03 | `SamplePackTests.Import_BothSamplePacks_SharesTracks_ButDuplicatesCampaign` (en partie : le second import est celui du pack de l'autre langue ; le rechargement du même pack et l'avertissement ne sont pas observés) |
| ECA-04 | `ImportExportServiceTests.Import_CancelledWhileCreatingCampaigns_KeepsTracksAndTheFirstCampaign`, `ImportExportServiceTests.Import_CancelledWhileCreatingFreeScenes_KeepsTheFirstOne` |
| ECA-05 | spec seule |

**Bilan :** 20 règles couvertes entièrement, 32 en partie, 81 spec seule, 1 retirée, 0 à couvrir, sur 134.
