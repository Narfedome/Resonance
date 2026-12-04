# Resonance : couverture des règles par les tests

Cette annexe relie chaque règle de la spec (`docs/specs/2026-12-02-resonance-design.md`) aux tests de `Resonance.Tests` qui l'observent ; chaque jalon qui ajoute ou retire un test la tient à jour. Un test est cité quand une de ses assertions observe la règle, même en partie ; « spec seule » veut dire qu'aucun test ne l'observe et que seule la spec la protège.

## Mixeur (`MIX`)

| Règle | Tests |
|---|---|
| MIX-01 | spec seule |
| MIX-02 | spec seule |
| MIX-03 | spec seule |
| MIX-04 | spec seule |
| MIX-05 | tranche 2 |
| MIX-06 | spec seule |
| MIX-07 | spec seule |
| MIX-08 | spec seule |
| MIX-09 | spec seule |
| MIX-10 | spec seule |
| MIX-11 | `ChannelStripViewModelTests.OneShot_RestartsFromTheBeginningOnEveryTap_WithoutPausing`, `ChannelStripViewModelTests.OneShot_NeverLoops_AndLoopingComesBackWhenItIsTurnedOff`, `DataServiceTests.GetSceneTrackKindCounts_SplitsLoopsAndOneShots` |
| MIX-12 | spec seule |
| MIX-13 | spec seule |
| MIX-14 | tranche 3 |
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
| CAM-05 | tranche 3 |
| CAM-06 | tranche 3 |
| CAM-07 | spec seule |
| CAM-08 | spec seule |
| CAM-09 | `DataServiceTests.DeleteScene_CascadesToSceneTracks`, `DataServiceTests.DeleteSession_CascadesToScenesAndSceneTracks`, `DataServiceTests.DeleteCampaign_CascadesToSessionsScenesAndSceneTracks_WithoutTouchingOthers`, `DataServiceTests.DeleteCampaign_SessionAndScene_RemoveTheItemItself` |
| CAM-10 | tranche 3 |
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
| BIB-05 | `DataServiceTests.GetItemsPage_PaginatesAndFiltersByCategory` |
| BIB-06 | spec seule |
| BIB-07 | spec seule |
| BIB-08 | spec seule |
| BIB-09 | `DataServiceTests.Search_FindsTracksByPartOfTheirTitle_IgnoringCase_AndCombinesWithTheCategory`, `DataServiceTests.Search_IgnoresAccentsAndCase`, `DataServiceTests.Search_FollowsARenamedTrack`, `DataServiceTests.Search_WithBlankText_ReturnsEverything`, `TextSearchTests.Normalize_LowersAndRemovesAccentsAndLigatures`, `TextSearchTests.Normalize_BlankText_IsEmpty` |
| BIB-10 | spec seule |
| BIB-11 | spec seule |
| BIB-12 | spec seule |
| BIB-13 | `TrackTagHelperTests.ExtractTitle_UsesArtistAndTitle_WhenBothPresent`, `TrackTagHelperTests.ExtractTitle_UsesTitleOnly_WhenArtistMissing`, `TrackTagHelperTests.ExtractTitle_FallsBackToFileName_WhenNoTitleTag`, `TrackTagHelperTests.ExtractTitle_TrimsWhitespace` |
| BIB-14 | `DataServiceTests.FindTrackByHash_FindsDuplicate_ButExcludesSelf`, `TrackTagHelperTests.ComputeSha256_IsStableForIdenticalContent_AndDiffersOtherwise` |
| BIB-15 | spec seule |
| BIB-16 | spec seule |
| BIB-17 | spec seule |
| BIB-18 | spec seule |
| BIB-19 | `LibraryMultiSelectionTests.CheckingItem_UpdatesSelectedCountAndSelectedIds`, `LibraryMultiSelectionTests.UncheckingItem_RemovesFromSelection` |
| BIB-20 | `LibraryMultiSelectionTests.Track_SyncsInitialIsSelected_FromPriorSelection`, `LibraryMultiSelectionTests.SelectIds_MarksOnlyLoadedMatchingItemsAsSelected`, `LibraryMultiSelectionTests.ContainsAll_TrueOnlyWhenEveryIdIsSelected`, `LibraryMultiSelectionTests.DeselectAll_ClearsSelectionAndUnchecksLoadedItems`, `DataServiceTests.GetItemIds_FiltersTracksByCategory` |
| BIB-21 | `LibraryMultiSelectionTests.Clear_ResetsCountButDoesNotUncheckLoadedItems` |
| BIB-22 | spec seule |
| BIB-23 | `DataServiceTests.DeleteItems_RemovesTracks_AndTheirSceneLinks`, `DataServiceTests.DeleteLibraryItem_Track_RemovesItsSceneLinks_ButNotOtherTracksLinks`, `DataServiceTests.DeleteItems_RemovesTheSceneLinksOfDeletedTracks_FromTheDatabase`, `DataServiceTests.GetSceneTracks_SkipsTracksDeletedFromLibrary` |
| BIB-24 | `DataServiceTests.GetAllReferencedFilePaths_KeepsSharedFile_ButDropsPathOnlyUsedByDeletedTrack`, `DataServiceTests.GetAllReferencedFilePaths_IncludesTrackFilePathsAndImagePaths` |
| BIB-25 | `DataServiceTests.EnsureCategory_IsIdempotent`, `DataServiceTests.EnsureCategory_WithBlankName_CreatesNothing`, `DataServiceTests.RenameCategory_ToNewName_RenamesInPlace_AndRetagsOnlyItsTracks`, `DataServiceTests.RenameCategory_UnknownName_ChangesNothing` |
| BIB-26 | spec seule |
| BIB-27 | `DataServiceTests.RenameCategory_RetagsTracks_AndMergesIntoExistingTarget` |
| BIB-28 | `DataServiceTests.DeleteCategory_DetachesTracks_WithoutDeletingThem`, `DataServiceTests.DeleteCategory_LeavesTracksOfOtherCategoriesAlone` |

## Import et export (`IOX`)

| Règle | Tests |
|---|---|
| IOX-01 | `ImportExportServiceTests.Export_ComputesTheHashOfTracksSavedWithoutOne`, `ImportExportServiceTests.Import_RejectsManifestTamperedAfterSigning` |
| IOX-02 | `ImportExportServiceTests.ExportImport_StructureOnly_RecreatesHierarchy_WithoutTouchingAudio`, `ImportExportServiceTests.ExportImport_StructureWithChannels_SameLibrary_ReusesExistingTrackByHash`, `ImportExportServiceTests.ExportImport_AudioLibraryOnly_ImportsAllTracks_WithoutCampaigns`, `ImportExportServiceTests.ExportImport_FullBackup_IncludesAllCampaignsAndLibrary`, `ImportExportServiceTests.FullBackup_KeepsChannels_AndUnusedTracks`, `ImportExportServiceTests.Import_AcceptsTheBoundaryExportLevels` |
| IOX-03 | spec seule |
| IOX-04 | spec seule |
| IOX-05 | `ImportExportServiceTests.Export_ReportsProgressPerTrack`, `ImportExportServiceTests.Export_StopsWhenCancelled` |
| IOX-06 | `ImportExportServiceTests.Export_SkipsTracksWhoseFileIsGone_AndImportDropsTheirChannels` |
| IOX-07 | `ImportExportServiceTests.Import_RejectsEntryWithPathOutsideExpectedLayout`, `ImportExportServiceTests.Import_RejectsAnUnexpectedEntry_EvenInAValidlySignedArchive`, `ImportExportServiceTests.Import_RejectsEntryExceedingSizeCap`, `ImportExportServiceTests.Import_RejectsManifestTamperedAfterSigning`, `ImportExportServiceTests.Import_RejectsManifestWithUnsupportedFormatVersion`, `ImportExportServiceTests.Import_RejectsAnInconsistentManifest` |
| IOX-08 | `ImportExportServiceTests.ExportImport_StructureOnly_RecreatesHierarchy_WithoutTouchingAudio`, `ImportExportServiceTests.ExportImport_StructureWithChannels_DifferentLibrary_CopiesFile_AndDedupsOnReimport`, `SamplePackTests.Import_BothSamplePacks_SharesTracks_ButDuplicatesCampaign` |
| IOX-09 | `ImportExportServiceTests.ExportImport_StructureWithChannels_SameLibrary_ReusesExistingTrackByHash`, `ImportExportServiceTests.ExportImport_StructureWithChannels_DifferentLibrary_CopiesFile_AndDedupsOnReimport`, `SamplePackTests.Import_BothSamplePacks_SharesTracks_ButDuplicatesCampaign` |
| IOX-10 | `ImportExportServiceTests.Import_RejectsTrackWhoseContentDoesNotMatchDeclaredHash`, `ImportExportServiceTests.Import_CountsAHashMismatchAsSuch`, `ImportExportServiceTests.Import_CountsAMissingAudioEntry_AndKeepsTheRest`, `ImportExportServiceTests.Import_RejectsAFileThatIsNotAudio_AndDeletesIt`, `ImportExportServiceTests.Export_SkipsTracksWhoseFileIsGone_AndImportDropsTheirChannels`, `TrackTagHelperTests.IsDecodableAudio_ReturnsFalse_ForNonAudioFile`, `TrackTagHelperTests.IsDecodableAudio_ReturnsTrue_ForValidAudioFile` |
| IOX-11 | `ImportExportServiceTests.ExportImport_AudioLibraryOnly_RegistersCustomTrackCategory` |
| IOX-12 | `ImportExportServiceTests.Import_PackFromBeforeSpellsWereRemoved_IgnoresSpellsAndTheirCategories` |
| IOX-13 | `ImportExportServiceTests.Import_ReportsExtractionThenVerificationProgress_AndMeasuresDurations`, `ImportExportServiceTests.Import_CountsAHashMismatchAsSuch`, `ImportExportServiceTests.Import_CountsAMissingAudioEntry_AndKeepsTheRest`, `ImportExportServiceTests.Import_RejectsAFileThatIsNotAudio_AndDeletesIt`, `ImportExportServiceTests.Import_CleansUpCopiedFile_WhenPersistingTrackFails` |
| IOX-14 | `ImportExportServiceTests.Import_CancelledWhileCreatingCampaigns_KeepsTracksAndTheFirstCampaign` |
| IOX-15 | `SamplePackTests.Import_SamplePack_CreatesOneCampaignWithPlayableScenes` |
| IOX-16 | spec seule |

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
| REG-06 | `DataServiceTests.GetAllReferencedFilePaths_IncludesTrackFilePathsAndImagePaths` |
| REG-07 | `DataServiceTests.DeleteAllTracks_RemovesTracksAndSceneLinks_AndReturnsThem` |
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
| ECR-03 | `FeedbackTests.Normalize_DropsWhereWhenKindDoesNotAskForIt` |
| ECR-04 | `FeedbackTests.CanSend_NeedsSummaryAndDetails`, `FeedbackTests.CanSend_RejectsTooLongSummary`, `FeedbackTests.CanSend_RejectsTooLongDetails` |
| ECR-05 | spec seule |
| ECR-06 | `FeedbackTests.Tail_KeepsLastLines` |
| ECR-07 | `FeedbackTests.SendAsync_PostsJsonWithAppKey` |
| ECR-08 | `FeedbackTests.Classify`, `FeedbackTests.SendAsync_NetworkFailure_IsRetry`, `FeedbackTests.Enqueue_RoundTripsAllFields` |
| ECR-09 | `FeedbackTests.Flush_SendsOldestFirst_AndEmptiesQueue`, `FeedbackTests.Flush_StopsAtFirstTransientFailure_AndKeepsTheRest`, `FeedbackTests.Flush_DeletesUnreadableFile` |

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
| ECA-01 | spec seule |
| ECA-02 | spec seule |
| ECA-03 | `SamplePackTests.Import_BothSamplePacks_SharesTracks_ButDuplicatesCampaign` |
| ECA-04 | `ImportExportServiceTests.Import_CancelledWhileCreatingCampaigns_KeepsTracksAndTheFirstCampaign` |
| ECA-05 | spec seule |

**Bilan :** 43 règles couvertes sur 129 ; 5 attendent les tranches 2 et 3 (MIX-05, MIX-14, CAM-05, CAM-06, CAM-10).
