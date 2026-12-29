using Resonance.Data;
using Resonance.Data.Entities;
using Resonance.Models;
using Resonance.Models.Library;
using Resonance.Services;

namespace Resonance.Tests;

/// <summary>
/// Base commune : une vraie base SQLite dans un fichier temporaire unique par test (":memory:" est
/// exclu car SQLiteAsyncConnection partage la connexion sous-jacente par chaîne de connexion, ce
/// qui ferait fuiter l'état d'un test à l'autre).
/// </summary>
public abstract class DatabaseTestBase : IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"resonance-tests-{Guid.NewGuid():N}.db3");

    protected AppDatabase Db { get; private set; } = null!;

    protected virtual IEnumerable<string> DefaultTrackCategories => Array.Empty<string>();

    public async Task InitializeAsync()
    {
        Db = new AppDatabase(_dbPath, DefaultTrackCategories);
        await Db.Initialization;
    }

    public async Task DisposeAsync()
    {
        await Db.Connection.CloseAsync();
        File.Delete(_dbPath);
    }
}

public class SceneDataServiceTests : DatabaseTestBase
{
    private SceneDataService Service => new(Db);

    [Fact]
    public async Task SaveCampaign_AssignsId_AndIsReadableBack()
    {
        var campaign = new Campaign { Title = "Curse of Strahd" };

        await Service.SaveCampaignAsync(campaign);

        Assert.True(campaign.Id > 0);
        var all = await Service.GetCampaignsAsync();
        Assert.Single(all);
        Assert.Equal("Curse of Strahd", all[0].Title);
    }

    [Fact]
    public async Task SaveCampaign_WithExistingId_Updates()
    {
        var campaign = new Campaign { Title = "Avant" };
        await Service.SaveCampaignAsync(campaign);

        campaign.Title = "Après";
        await Service.SaveCampaignAsync(campaign);

        var all = await Service.GetCampaignsAsync();
        Assert.Single(all);
        Assert.Equal("Après", all[0].Title);
    }

    [Fact]
    public async Task GetSessions_FiltersByCampaign()
    {
        await Service.SaveSessionAsync(new Session { CampaignId = 1, Title = "C1-S1" });
        await Service.SaveSessionAsync(new Session { CampaignId = 1, Title = "C1-S2" });
        await Service.SaveSessionAsync(new Session { CampaignId = 2, Title = "C2-S1" });

        var sessions = await Service.GetSessionsAsync(1);

        Assert.Equal(2, sessions.Count);
        Assert.All(sessions, s => Assert.Equal(1, s.CampaignId));
    }

    [Fact]
    public async Task SceneTrack_RoundTrip_PreservesAllSettings_AndOrdersByPosition()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Rain", FilePath = @"C:\rain.mp3" };
        await library.SaveLibraryItemAsync(track);

        await Service.SaveSceneTrackAsync(new SceneTrack
        {
            SceneId = 1,
            Track = track,
            Position = 1,
            Volume = 0.3,
            IsLooping = false,
            AutoPlay = true,
            FadeIn = true,
            FadeOut = true
        });
        await Service.SaveSceneTrackAsync(new SceneTrack
        {
            SceneId = 1,
            Track = track,
            Position = 0,
            Volume = 0.9
        });

        var loaded = await Service.GetSceneTracksAsync(1);

        Assert.Equal(2, loaded.Count);
        Assert.Equal(new[] { 0, 1 }, loaded.Select(st => st.Position).ToArray());

        var st1 = loaded[1];
        Assert.Equal(0.3, st1.Volume);
        Assert.False(st1.IsLooping);
        Assert.True(st1.AutoPlay);
        Assert.True(st1.FadeIn);
        Assert.True(st1.FadeOut);
        Assert.Equal("Rain", st1.Track.Title);

        // Le volume de la piste jointe reflète celui du strip, pas le volume par défaut de la track.
        Assert.Equal(0.3, st1.Track.Volume);
    }

    [Fact]
    public async Task GetSceneTracks_SkipsTracksDeletedFromLibrary()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Ghost", FilePath = @"C:\ghost.mp3" };
        await library.SaveLibraryItemAsync(track);
        await Service.SaveSceneTrackAsync(new SceneTrack { SceneId = 1, Track = track });

        await library.DeleteLibraryItem(track);

        Assert.Empty(await Service.GetSceneTracksAsync(1));
    }

    [Fact]
    public async Task UpdateSceneTrack_PersistsEverySetting()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Wind" };
        await library.SaveLibraryItemAsync(track);

        var sceneTrack = new SceneTrack { SceneId = 1, Track = track, Volume = 1.0 };
        await Service.SaveSceneTrackAsync(sceneTrack);

        await Service.UpdateSceneTrackAsync(sceneTrack.Id, volume: 0.5, isLooping: false, autoPlay: true, fadeIn: true, fadeOut: true, isOneShot: true);

        var loaded = (await Service.GetSceneTracksAsync(1)).Single();
        Assert.Equal(0.5, loaded.Volume);
        Assert.False(loaded.IsLooping);
        Assert.True(loaded.AutoPlay);
        Assert.True(loaded.FadeIn);
        Assert.True(loaded.FadeOut);
        Assert.True(loaded.IsOneShot);
    }

    [Fact]
    public async Task UpdateSceneTrackSettings_PersistsSettings_ButPreservesAutoPlay()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Wind" };
        await library.SaveLibraryItemAsync(track);

        var sceneTrack = new SceneTrack { SceneId = 1, Track = track, Volume = 1.0, AutoPlay = true };
        await Service.SaveSceneTrackAsync(sceneTrack);

        // La sauvegarde automatique du mixer ne doit jamais écraser l'AutoPlay, qui est un
        // réglage explicite de l'utilisateur.
        await Service.UpdateSceneTrackSettingsAsync(sceneTrack.Id, volume: 0.4, isLooping: false, fadeIn: true, fadeOut: true);

        var loaded = (await Service.GetSceneTracksAsync(1)).Single();
        Assert.Equal(0.4, loaded.Volume);
        Assert.False(loaded.IsLooping);
        Assert.True(loaded.FadeIn);
        Assert.True(loaded.FadeOut);
        Assert.True(loaded.AutoPlay);
    }

    [Fact]
    public async Task DeleteScene_CascadesToSceneTracks()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Storm" };
        await library.SaveLibraryItemAsync(track);

        var scene = new Scene { SessionId = 1, Title = "Bataille" };
        await Service.SaveSceneAsync(scene);
        await Service.SaveSceneTrackAsync(new SceneTrack { SceneId = scene.Id, Track = track });

        await Service.DeleteSceneAsync(scene);

        Assert.Equal(0, await Db.Connection.Table<SceneTrackEntity>().CountAsync());
    }

    [Fact]
    public async Task DeleteSession_CascadesToScenesAndSceneTracks()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Storm" };
        await library.SaveLibraryItemAsync(track);

        var session = new Session { CampaignId = 1, Title = "Chapitre" };
        await Service.SaveSessionAsync(session);
        var scene = new Scene { SessionId = session.Id, Title = "Bataille" };
        await Service.SaveSceneAsync(scene);
        await Service.SaveSceneTrackAsync(new SceneTrack { SceneId = scene.Id, Track = track });

        await Service.DeleteSessionAsync(session);

        Assert.Equal(0, await Db.Connection.Table<SceneEntity>().CountAsync());
        Assert.Equal(0, await Db.Connection.Table<SceneTrackEntity>().CountAsync());
    }

    [Fact]
    public async Task DeleteCampaign_CascadesToSessionsScenesAndSceneTracks_WithoutTouchingOthers()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Storm" };
        await library.SaveLibraryItemAsync(track);

        var campaign = new Campaign { Title = "Condamnée" };
        await Service.SaveCampaignAsync(campaign);
        var session = new Session { CampaignId = campaign.Id, Title = "Chapitre" };
        await Service.SaveSessionAsync(session);
        var scene = new Scene { SessionId = session.Id, Title = "Bataille" };
        await Service.SaveSceneAsync(scene);
        await Service.SaveSceneTrackAsync(new SceneTrack { SceneId = scene.Id, Track = track });

        // Une seconde campagne complète qui doit rester intacte.
        var other = new Campaign { Title = "Épargnée" };
        await Service.SaveCampaignAsync(other);
        var otherSession = new Session { CampaignId = other.Id, Title = "Autre chapitre" };
        await Service.SaveSessionAsync(otherSession);
        var otherScene = new Scene { SessionId = otherSession.Id, Title = "Autre scène" };
        await Service.SaveSceneAsync(otherScene);
        await Service.SaveSceneTrackAsync(new SceneTrack { SceneId = otherScene.Id, Track = track });

        await Service.DeleteCampaignAsync(campaign);

        Assert.Empty(await Service.GetSessionsAsync(campaign.Id));
        Assert.Equal(0, await Db.Connection.Table<SceneEntity>().Where(s => s.SessionId == session.Id).CountAsync());
        Assert.Equal(0, await Db.Connection.Table<SceneTrackEntity>().Where(st => st.SceneId == scene.Id).CountAsync());

        Assert.Single(await Service.GetSessionsAsync(other.Id));
        Assert.Single(await Service.GetScenesAsync(otherSession.Id));
        Assert.Single(await Service.GetSceneTracksAsync(otherScene.Id));
    }

    [Fact]
    public async Task GetOrCreateOrphanScene_ReusesTheSameScene_AndSurvivesStartupPurge()
    {
        var first = await Service.GetOrCreateOrphanSceneAsync();
        var second = await Service.GetOrCreateOrphanSceneAsync();

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(SceneDataService.OrphanSceneSessionId, first.SessionId);

        // La purge des orphelins au lancement exclut volontairement SessionId = 0 (session libre).
        var reopened = new AppDatabase(Db.Connection.DatabasePath);
        await reopened.Initialization;
        Assert.Equal(1, await reopened.Connection.Table<SceneEntity>().Where(s => s.Id == first.Id).CountAsync());
    }

    [Fact]
    public async Task GetFreeScenes_CreatesTheFirstOne_WhenNoneExist()
    {
        var scenes = await Service.GetFreeScenesAsync();

        var only = Assert.Single(scenes);
        Assert.Equal(SceneDataService.FreeformDefaultTitle, only.Title);
        Assert.True(only.IsFree);
        Assert.Equal(only.Id, (await Service.GetOrCreateOrphanSceneAsync()).Id);
    }

    [Fact]
    public async Task CreateFreeScene_KeepsIconAndFavorite_AndGoesLast()
    {
        var first = await Service.GetOrCreateOrphanSceneAsync();

        var market = await Service.CreateFreeSceneAsync("Marché animé", "market", isFavorite: true);
        var draft = await Service.CreateFreeSceneAsync("Brouillon", "quill", isFavorite: false);

        var scenes = await Service.GetFreeScenesAsync();
        Assert.Equal(new[] { first.Id, market.Id, draft.Id }, scenes.Select(s => s.Id));

        var reread = scenes[1];
        Assert.Equal("Marché animé", reread.Title);
        Assert.Equal("market", reread.Icon);
        Assert.True(reread.IsFavorite);
        Assert.False(scenes[2].IsFavorite);

        // Jamais visibles comme scènes d'un chapitre réel.
        Assert.All(scenes, s => Assert.Equal(SceneDataService.OrphanSceneSessionId, s.SessionId));
    }

    [Fact]
    public async Task CreateFreeScene_AfterDeletions_IsStillLast()
    {
        var a = await Service.CreateFreeSceneAsync("A", "campfire", isFavorite: false);
        var b = await Service.CreateFreeSceneAsync("B", "campfire", isFavorite: false);
        await Service.CreateFreeSceneAsync("C", "campfire", isFavorite: false);
        await Service.CreateFreeSceneAsync("D", "campfire", isFavorite: false);
        await Service.DeleteSceneAsync(a);
        await Service.DeleteSceneAsync(b);

        await Service.CreateFreeSceneAsync("E", "campfire", isFavorite: false);

        var titles = (await Service.GetFreeScenesAsync()).Select(s => s.Title);
        Assert.Equal(new[] { "C", "D", "E" }, titles);
    }

    [Fact]
    public async Task GetExportableFreeScenes_SkipsTheUntouchedDefaultScene()
    {
        await Service.GetFreeScenesAsync();
        await Service.CreateFreeSceneAsync("Taverne", "tavern", isFavorite: false);

        var exportable = await Service.GetExportableFreeScenesAsync();

        Assert.Equal("Taverne", Assert.Single(exportable).Title);
    }

    [Fact]
    public async Task GetExportableFreeScenes_KeepsTheDefaultScene_OnceItHasAChannel()
    {
        var defaultScene = Assert.Single(await Service.GetFreeScenesAsync());
        await Service.CreateFreeSceneAsync("Taverne", "tavern", isFavorite: false);
        var track = new Track { Title = "Pluie", FilePath = @"C:\pluie.mp3" };
        await new LibraryDataService(Db).SaveLibraryItemAsync(track);
        await Service.SaveSceneTrackAsync(new SceneTrack { SceneId = defaultScene.Id, Track = track });

        var exportable = await Service.GetExportableFreeScenesAsync();

        Assert.Equal(new[] { SceneDataService.FreeformDefaultTitle, "Taverne" }, exportable.Select(s => s.Title));
    }

    [Fact]
    public async Task GetExportableFreeScenes_SkipsTheDefaultScene_WhenOnlyItsIconWasEdited()
    {
        await EditDefaultSceneAsync(displayedTitle: "Scène libre", enteredTitle: "Scène libre");

        Assert.Empty(await Service.GetExportableFreeScenesAsync());
    }

    [Fact]
    public async Task GetExportableFreeScenes_KeepsTheEmptyDefaultScene_OnceRenamed()
    {
        await EditDefaultSceneAsync(displayedTitle: "Scène libre", enteredTitle: "Taverne");

        Assert.Equal("Taverne", Assert.Single(await Service.GetExportableFreeScenesAsync()).Title);
    }

    /// <summary>Modifie l'icône et le nom de la scène par défaut, comme le dialogue de modification.</summary>
    private async Task EditDefaultSceneAsync(string displayedTitle, string enteredTitle)
    {
        var scene = Assert.Single(await Service.GetFreeScenesAsync());
        scene.Title = SceneDataService.FreeSceneTitleToSave(scene.Title, displayedTitle, enteredTitle);
        scene.Icon = "tavern";
        await Service.SaveSceneAsync(scene);
    }

    [Fact]
    public async Task GetExportableFreeScenes_CreatesNothing()
    {
        Assert.Empty(await Service.GetExportableFreeScenesAsync());

        Assert.Empty(await Service.GetScenesAsync(SceneDataService.OrphanSceneSessionId));
    }

    [Fact]
    public async Task SaveScene_PersistsFavoriteAndIconChanges()
    {
        var scene = await Service.CreateFreeSceneAsync("Combat", "swords", isFavorite: false);

        scene.IsFavorite = true;
        scene.Icon = "dragon";
        scene.Title = "Combat final";
        await Service.SaveSceneAsync(scene);

        var reread = (await Service.GetFreeScenesAsync()).Single(s => s.Id == scene.Id);
        Assert.True(reread.IsFavorite);
        Assert.Equal("dragon", reread.Icon);
        Assert.Equal("Combat final", reread.Title);
    }

    [Fact]
    public async Task GetSceneTrackKindCounts_SplitsLoopsAndOneShots()
    {
        var scene = await Service.CreateFreeSceneAsync("Repos au camp", "campfire", isFavorite: true);
        await Db.Connection.InsertAllAsync(new[]
        {
            new SceneTrackEntity { SceneId = scene.Id, TrackId = 1, IsOneShot = false },
            new SceneTrackEntity { SceneId = scene.Id, TrackId = 2, IsOneShot = false },
            new SceneTrackEntity { SceneId = scene.Id, TrackId = 3, IsOneShot = true },
            new SceneTrackEntity { SceneId = scene.Id + 1, TrackId = 4, IsOneShot = true },
        });

        var (loops, oneShots) = await Service.GetSceneTrackKindCountsAsync(scene.Id);

        Assert.Equal(2, loops);
        Assert.Equal(1, oneShots);
    }

    [Fact]
    public async Task ReorderScenes_AssignsPositionsInGivenOrder_AndSkipsUnknownIds()
    {
        var a = new Scene { SessionId = 1, Title = "A" };
        var b = new Scene { SessionId = 1, Title = "B" };
        var c = new Scene { SessionId = 1, Title = "C" };
        await Service.SaveSceneAsync(a);
        await Service.SaveSceneAsync(b);
        await Service.SaveSceneAsync(c);

        await Service.ReorderScenesAsync(new List<int> { c.Id, 9999, a.Id, b.Id });

        var titles = (await Service.GetScenesAsync(1)).Select(s => s.Title).ToArray();
        Assert.Equal(new[] { "C", "A", "B" }, titles);
    }

    [Fact]
    public async Task ReorderSceneTracks_ChangesLoadOrder()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Loop" };
        await library.SaveLibraryItemAsync(track);
        var first = new SceneTrack { SceneId = 1, Track = track, Position = 0, Volume = 0.1 };
        var second = new SceneTrack { SceneId = 1, Track = track, Position = 1, Volume = 0.2 };
        await Service.SaveSceneTrackAsync(first);
        await Service.SaveSceneTrackAsync(second);

        await Service.ReorderSceneTracksAsync(new List<int> { second.Id, first.Id });

        var loaded = await Service.GetSceneTracksAsync(1);
        Assert.Equal(new[] { second.Id, first.Id }, loaded.Select(st => st.Id).ToArray());
    }

    [Fact]
    public async Task UpdateSceneTrack_WithUnknownId_IsANoOp()
    {
        await Service.UpdateSceneTrackAsync(9999, 0.5, true, true, true, true, true);
        await Service.UpdateSceneTrackSettingsAsync(9999, 0.5, true, true, true);
        await Service.UpdateSceneTrackVolumeAsync(9999, 0.5f);

        Assert.Equal(0, await Db.Connection.Table<SceneTrackEntity>().CountAsync());
    }

    [Fact]
    public async Task DeleteSceneTrack_RemovesOnlyThatStrip()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Rain" };
        await library.SaveLibraryItemAsync(track);
        var kept = new SceneTrack { SceneId = 1, Track = track, Position = 0 };
        var removed = new SceneTrack { SceneId = 1, Track = track, Position = 1 };
        await Service.SaveSceneTrackAsync(kept);
        await Service.SaveSceneTrackAsync(removed);

        await Service.DeleteSceneTrackAsync(removed);

        Assert.Equal(kept.Id, (await Service.GetSceneTracksAsync(1)).Single().Id);
        Assert.Single(await library.GetAllItemsTypeAsync(typeof(Track)));
    }

    // --- Tests ajoutés pour les mutants survivants de Stryker ---

    [Fact]
    public async Task SaveSession_WithExistingId_Updates()
    {
        var session = new Session { CampaignId = 1, Title = "Avant" };
        await Service.SaveSessionAsync(session);

        session.Title = "Après";
        await Service.SaveSessionAsync(session);

        Assert.Equal("Après", (await Service.GetSessionsAsync(1)).Single().Title);
    }

    [Fact]
    public async Task SaveScene_WithExistingId_Updates()
    {
        var scene = new Scene { SessionId = 1, Title = "Avant" };
        await Service.SaveSceneAsync(scene);

        scene.Title = "Après";
        await Service.SaveSceneAsync(scene);

        Assert.Equal("Après", (await Service.GetScenesAsync(1)).Single().Title);
    }

    [Fact]
    public async Task SaveSceneTrack_WithExistingId_Updates()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Rain" };
        await library.SaveLibraryItemAsync(track);
        var sceneTrack = new SceneTrack { SceneId = 1, Track = track, Volume = 1.0 };
        await Service.SaveSceneTrackAsync(sceneTrack);

        sceneTrack.Volume = 0.2;
        await Service.SaveSceneTrackAsync(sceneTrack);

        Assert.Equal(0.2, (await Service.GetSceneTracksAsync(1)).Single().Volume);
    }

    [Fact]
    public async Task UpdateSceneTrackVolume_PersistsVolume()
    {
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Rain" };
        await library.SaveLibraryItemAsync(track);
        var sceneTrack = new SceneTrack { SceneId = 1, Track = track, Volume = 1.0 };
        await Service.SaveSceneTrackAsync(sceneTrack);

        await Service.UpdateSceneTrackVolumeAsync(sceneTrack.Id, 0.25f);

        Assert.Equal(0.25, (await Service.GetSceneTracksAsync(1)).Single().Volume, 6);
    }

    [Fact]
    public async Task DeleteCampaign_SessionAndScene_RemoveTheItemItself()
    {
        var campaign = new Campaign { Title = "C" };
        await Service.SaveCampaignAsync(campaign);
        var session = new Session { CampaignId = campaign.Id, Title = "S" };
        await Service.SaveSessionAsync(session);
        var scene = new Scene { SessionId = session.Id, Title = "Sc" };
        await Service.SaveSceneAsync(scene);

        await Service.DeleteSceneAsync(scene);
        Assert.Empty(await Service.GetScenesAsync(session.Id));

        await Service.DeleteSessionAsync(session);
        Assert.Empty(await Service.GetSessionsAsync(campaign.Id));

        await Service.DeleteCampaignAsync(campaign);
        Assert.Empty(await Service.GetCampaignsAsync());
    }

    [Fact]
    public async Task GetSceneTracks_SkipsALinkWhoseTrackNoLongerExists()
    {
        // Lien vers une piste absente (base abîmée, suppression interrompue) : ignoré au chargement
        // de la scène au lieu de la faire planter.
        var library = new LibraryDataService(Db);
        var track = new Track { Title = "Rain" };
        await library.SaveLibraryItemAsync(track);
        await Service.SaveSceneTrackAsync(new SceneTrack { SceneId = 1, Track = track, Position = 0 });
        await Db.Connection.InsertAsync(new SceneTrackEntity { SceneId = 1, TrackId = 9999, Position = 1 });

        var loaded = await Service.GetSceneTracksAsync(1);

        Assert.Equal("Rain", loaded.Single().Track.Title);
    }
}

/// <summary>
/// Appels faits juste après l'ouverture de la base, sans attendre son initialisation (premier
/// lancement : la page affichée interroge déjà la base) : chaque service doit attendre lui-même la
/// création des tables au lieu de tomber sur "no such table".
/// </summary>
public class FreshDatabaseTests
{
    public static TheoryData<string> Calls => new()
    {
        "GetCampaigns", "SaveCampaign", "DeleteCampaign", "GetSessions", "SaveSession", "DeleteSession",
        "GetScenes", "SaveScene", "DeleteScene", "OrphanScene", "GetSceneTracks", "SaveSceneTrack",
        "DeleteSceneTrack", "UpdateSceneTrack", "UpdateSceneTrackSettings", "UpdateSceneTrackVolume", "Reorder",
        "GetAllItems", "GetItemsPage", "FindTrackByHash", "GetCategoryNames", "EnsureCategory", "RenameCategory",
        "DeleteCategory", "CountTracksUsingFile", "GetReferencedFilePaths", "SaveLibraryItem", "DeleteAllTracks",
        "GetItemIds", "DeleteItems", "DeleteLibraryItem", "UpdateTrackImagePath",
    };

    [Theory]
    [MemberData(nameof(Calls))]
    public async Task ServiceCall_RightAfterOpening_WaitsForTheTables(string call)
    {
        var path = Path.Combine(Path.GetTempPath(), $"resonance-tests-{Guid.NewGuid():N}.db3");
        var db = new AppDatabase(path);
        var scenes = new SceneDataService(db);
        var library = new LibraryDataService(db);
        try
        {
            Task task = call switch
            {
                "GetCampaigns" => scenes.GetCampaignsAsync(),
                "SaveCampaign" => scenes.SaveCampaignAsync(new Campaign { Title = "C" }),
                "DeleteCampaign" => scenes.DeleteCampaignAsync(new Campaign { Id = 1 }),
                "GetSessions" => scenes.GetSessionsAsync(1),
                "SaveSession" => scenes.SaveSessionAsync(new Session { CampaignId = 1 }),
                "DeleteSession" => scenes.DeleteSessionAsync(new Session { Id = 1 }),
                "GetScenes" => scenes.GetScenesAsync(1),
                "SaveScene" => scenes.SaveSceneAsync(new Scene { SessionId = 1 }),
                "DeleteScene" => scenes.DeleteSceneAsync(new Scene { Id = 1 }),
                "OrphanScene" => scenes.GetOrCreateOrphanSceneAsync(),
                "GetSceneTracks" => scenes.GetSceneTracksAsync(1),
                "SaveSceneTrack" => scenes.SaveSceneTrackAsync(new SceneTrack { SceneId = 1, Track = new Track { Id = 1 } }),
                "DeleteSceneTrack" => scenes.DeleteSceneTrackAsync(new SceneTrack { Id = 1, Track = new Track() }),
                "UpdateSceneTrack" => scenes.UpdateSceneTrackAsync(1, 0.5, true, true, true, true, true),
                "UpdateSceneTrackSettings" => scenes.UpdateSceneTrackSettingsAsync(1, 0.5, true, true, true),
                "UpdateSceneTrackVolume" => scenes.UpdateSceneTrackVolumeAsync(1, 0.5f),
                "Reorder" => scenes.ReorderScenesAsync(new List<int> { 1 }),
                "GetAllItems" => library.GetAllItemsTypeAsync(typeof(Track)),
                "GetItemsPage" => library.GetItemsPageAsync(typeof(Track), 0, 10),
                "FindTrackByHash" => library.FindTrackByHashAsync("abc", 0),
                "GetCategoryNames" => library.GetCategoryNamesAsync(typeof(Track)),
                "EnsureCategory" => library.EnsureCategoryAsync(typeof(Track), "Ambiance"),
                "RenameCategory" => library.RenameCategoryAsync(typeof(Track), "A", "B"),
                "DeleteCategory" => library.DeleteCategoryAsync(typeof(Track), "A"),
                "CountTracksUsingFile" => library.CountTracksWithFilePathAsync(@"C:\a.mp3", 0),
                "GetItemIds" => library.GetItemIdsAsync(typeof(Track), null),
                "DeleteItems" => library.DeleteItemsAsync(typeof(Track), new[] { 1 }),
                "DeleteLibraryItem" => library.DeleteLibraryItem(new Track { Id = 1 }),
                "UpdateTrackImagePath" => library.UpdateTrackImagePathAsync(1, "a.png"),
                "GetReferencedFilePaths" => library.GetAllReferencedFilePathsAsync(),
                "SaveLibraryItem" => library.SaveLibraryItemAsync(new Track { Title = "T" }),
                "DeleteAllTracks" => library.DeleteAllTracksAsync(),
                _ => throw new ArgumentOutOfRangeException(nameof(call)),
            };
            await task;
        }
        finally
        {
            await db.Initialization;
            await db.Connection.CloseAsync();
            File.Delete(path);
        }
    }
}

public class AppDatabaseMigrationTests
{
    [Fact]
    public async Task Initialization_PurgesOrphansLeftByOldNonCascadingDeletes()
    {
        var path = Path.Combine(Path.GetTempPath(), $"resonance-tests-{Guid.NewGuid():N}.db3");
        var db = new AppDatabase(path);
        try
        {
            await db.Initialization;

            // Simule l'état laissé par les anciennes suppressions sans cascade : enfants sans parent.
            await db.Connection.InsertAsync(new SessionEntity { CampaignId = 999, Title = "Orphelin" });
            await db.Connection.InsertAsync(new SceneEntity { SessionId = 999, Title = "Orpheline" });
            await db.Connection.InsertAsync(new SceneTrackEntity { SceneId = 999, TrackId = 999 });

            // Relance l'initialisation (nouveau démarrage de l'appli sur la même base).
            var reopened = new AppDatabase(path);
            await reopened.Initialization;

            Assert.Equal(0, await reopened.Connection.Table<SessionEntity>().CountAsync());
            Assert.Equal(0, await reopened.Connection.Table<SceneEntity>().CountAsync());
            Assert.Equal(0, await reopened.Connection.Table<SceneTrackEntity>().CountAsync());
        }
        finally
        {
            await db.Connection.CloseAsync();
            File.Delete(path);
        }
    }

    // --- Bases créées par d'anciennes versions de l'appli (colonnes ajoutées depuis absentes) ---

    /// <summary>
    /// Crée une base au format d'une ancienne version (SQL brut, avant tout passage d'AppDatabase),
    /// l'ouvre avec AppDatabase puis passe la connexion migrée au test.
    /// </summary>
    private static async Task WithLegacyDatabaseAsync(string legacySql, Func<SQLite.SQLiteConnection, Task> assert)
    {
        var path = Path.Combine(Path.GetTempPath(), $"resonance-tests-{Guid.NewGuid():N}.db3");
        var raw = new SQLite.SQLiteConnection(path);
        foreach (var statement in legacySql.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            raw.Execute(statement);
        raw.Close();

        var db = new AppDatabase(path);
        try
        {
            await db.Initialization;
            await assert(db.Connection.GetConnection());
        }
        finally
        {
            await db.Connection.CloseAsync();
            File.Delete(path);
        }
    }

    private static List<string> Column(SQLite.SQLiteConnection c, string sql) =>
        c.QueryScalars<string>(sql).Select(v => v ?? "NULL").ToList();

    private const string LegacyStructure = """
        CREATE TABLE CampaignEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, Title VARCHAR);
        CREATE TABLE SessionEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, CampaignId INTEGER, Title VARCHAR);
        CREATE TABLE SceneEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, SessionId INTEGER, Title VARCHAR);
        INSERT INTO CampaignEntity (Title) VALUES ('A'), ('B'), ('C');
        INSERT INTO SessionEntity (CampaignId, Title) VALUES (1, 'A1'), (2, 'B1'), (1, 'A2'), (2, 'B2'), (1, 'A3');
        INSERT INTO SceneEntity (SessionId, Title) VALUES (1, 'A1a'), (1, 'A1b'), (2, 'B1a')
        """;

    [Fact]
    public async Task LegacyDatabase_GetsPositionsBackfilledInCreationOrder()
    {
        await WithLegacyDatabaseAsync(LegacyStructure, c =>
        {
            Assert.Equal(new[] { "0", "1", "2" }, Column(c, "SELECT CAST(Position AS TEXT) FROM CampaignEntity ORDER BY Id"));
            // Numérotées par campagne : A1, A2, A3 → 0, 1, 2 ; B1, B2 → 0, 1.
            Assert.Equal(new[] { "0", "0", "1", "1", "2" }, Column(c, "SELECT CAST(Position AS TEXT) FROM SessionEntity ORDER BY Id"));
            Assert.Equal(new[] { "0", "1", "0" }, Column(c, "SELECT CAST(Position AS TEXT) FROM SceneEntity ORDER BY Id"));
            // Colonne ajoutée par la migration (NOT NULL DEFAULT 0), pas complétée en nullable par SQLite-net.
            foreach (var table in new[] { "CampaignEntity", "SessionEntity", "SceneEntity" })
                Assert.Equal(new[] { "1|0" }, Column(c, $"SELECT \"notnull\" || '|' || dflt_value FROM pragma_table_info('{table}') WHERE name = 'Position'"));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task DatabaseMigratedWithNullPositions_GetsThemBackfilled()
    {
        // Base déjà passée par l'ancien ordre de migration : colonne Position présente mais à NULL.
        await WithLegacyDatabaseAsync("""
            CREATE TABLE CampaignEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, Title VARCHAR, Position INTEGER);
            CREATE TABLE SessionEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, CampaignId INTEGER, Title VARCHAR, Position INTEGER);
            CREATE TABLE SceneEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, SessionId INTEGER, Title VARCHAR, Position INTEGER);
            INSERT INTO CampaignEntity (Title) VALUES ('A'), ('B');
            INSERT INTO SessionEntity (CampaignId, Title) VALUES (1, 'A1'), (1, 'A2');
            INSERT INTO SceneEntity (SessionId, Title) VALUES (1, 'A1a'), (1, 'A1b')
            """, c =>
        {
            Assert.Equal(new[] { "0", "1" }, Column(c, "SELECT CAST(Position AS TEXT) FROM CampaignEntity ORDER BY Id"));
            Assert.Equal(new[] { "0", "1" }, Column(c, "SELECT CAST(Position AS TEXT) FROM SessionEntity ORDER BY Id"));
            Assert.Equal(new[] { "0", "1" }, Column(c, "SELECT CAST(Position AS TEXT) FROM SceneEntity ORDER BY Id"));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task UpToDateDatabase_KeepsItsCustomOrder()
    {
        // Ordre choisi par glisser-déposer : un redémarrage ne doit pas le remplacer par l'ordre de création.
        await WithLegacyDatabaseAsync("""
            CREATE TABLE CampaignEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, Title VARCHAR, Position INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE SessionEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, CampaignId INTEGER, Title VARCHAR, Position INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE SceneEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, SessionId INTEGER, Title VARCHAR, Position INTEGER NOT NULL DEFAULT 0);
            INSERT INTO CampaignEntity (Title, Position) VALUES ('A', 2), ('B', 0), ('C', 1);
            INSERT INTO SessionEntity (CampaignId, Title, Position) VALUES (1, 'A1', 1), (1, 'A2', 0);
            INSERT INTO SceneEntity (SessionId, Title, Position) VALUES (1, 'A1a', 1), (1, 'A1b', 0)
            """, c =>
        {
            Assert.Equal(new[] { "2", "0", "1" }, Column(c, "SELECT CAST(Position AS TEXT) FROM CampaignEntity ORDER BY Id"));
            Assert.Equal(new[] { "1", "0" }, Column(c, "SELECT CAST(Position AS TEXT) FROM SessionEntity ORDER BY Id"));
            Assert.Equal(new[] { "1", "0" }, Column(c, "SELECT CAST(Position AS TEXT) FROM SceneEntity ORDER BY Id"));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task LegacySceneTracks_GetLoopOnAndFadesOff()
    {
        await WithLegacyDatabaseAsync(LegacyStructure + """
            ;
            CREATE TABLE TrackEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, Title VARCHAR, ImagePath VARCHAR, FilePath VARCHAR, Duration BIGINT, DefaultVolume FLOAT);
            INSERT INTO TrackEntity (Title, ImagePath, FilePath, Duration, DefaultVolume) VALUES ('Taverne', '', 'a.mp3', 0, 1);
            CREATE TABLE SceneTrackEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, SceneId INTEGER, TrackId INTEGER, Volume FLOAT, Position INTEGER, AutoPlay INTEGER);
            INSERT INTO SceneTrackEntity (SceneId, TrackId, Volume, Position, AutoPlay) VALUES (1, 1, 1, 0, 0)
            """, c =>
        {
            // La boucle était le comportement par défaut avant l'ajout du réglage : elle doit le rester.
            Assert.Equal(new[] { "1|0|0|0" }, Column(c, "SELECT IsLooping || '|' || FadeIn || '|' || FadeOut || '|' || IsOneShot FROM SceneTrackEntity"));
            Assert.Equal(new[] { "|" }, Column(c, "SELECT Hash || '|' || Category FROM TrackEntity"));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task DatabaseMigratedWithNullSettings_GetsTheIntendedDefaults_WithoutTouchingChosenOnes()
    {
        // Base passée par l'ancien ordre de migration : colonnes présentes mais NULL sur les lignes
        // jamais réécrites depuis. Une valeur choisie par l'utilisateur (0 explicite) reste telle quelle.
        await WithLegacyDatabaseAsync(LegacyStructure + """
            ;
            CREATE TABLE TrackEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, Title VARCHAR, ImagePath VARCHAR, FilePath VARCHAR, Duration BIGINT, DefaultVolume FLOAT, Hash VARCHAR, Category VARCHAR);
            INSERT INTO TrackEntity (Title, ImagePath, FilePath, Duration, DefaultVolume) VALUES ('Taverne', '', 'a.mp3', 0, 1);
            CREATE TABLE SceneTrackEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, SceneId INTEGER, TrackId INTEGER, Volume FLOAT, Position INTEGER, AutoPlay INTEGER, IsLooping INTEGER, FadeIn INTEGER, FadeOut INTEGER);
            INSERT INTO SceneTrackEntity (SceneId, TrackId, Volume, Position, AutoPlay) VALUES (1, 1, 1, 0, 0);
            INSERT INTO SceneTrackEntity (SceneId, TrackId, Volume, Position, AutoPlay, IsLooping, FadeIn, FadeOut) VALUES (1, 1, 1, 1, 0, 0, 1, 1)
            """, c =>
        {
            Assert.Equal(new[] { "1|0|0", "0|1|1" }, Column(c, "SELECT IsLooping || '|' || FadeIn || '|' || FadeOut FROM SceneTrackEntity ORDER BY Id"));
            Assert.Equal(new[] { "|" }, Column(c, "SELECT Hash || '|' || Category FROM TrackEntity"));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task TracksSavedBeforeSearch_GetTheirSearchTitleBackfilled()
    {
        await WithLegacyDatabaseAsync("""
            CREATE TABLE TrackEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, Title VARCHAR, ImagePath VARCHAR, FilePath VARCHAR, Duration BIGINT, DefaultVolume FLOAT, Hash VARCHAR, Category VARCHAR);
            INSERT INTO TrackEntity (Title, ImagePath, FilePath, Duration, DefaultVolume, Hash, Category) VALUES ('Écho de la Forêt', '', 'a.mp3', 0, 1, '', '');
            INSERT INTO TrackEntity (Title, ImagePath, FilePath, Duration, DefaultVolume, Hash, Category) VALUES ('Cœur de taverne', '', 'b.mp3', 0, 1, '', '')
            """, c =>
        {
            Assert.Equal(new[] { "echo de la foret", "coeur de taverne" }, Column(c, "SELECT SearchTitle FROM TrackEntity ORDER BY Id"));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task LegacyCategories_AreAttachedToTracks()
    {
        await WithLegacyDatabaseAsync("""
            CREATE TABLE CategoryEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name VARCHAR);
            INSERT INTO CategoryEntity (Name) VALUES ('Ambiance')
            """, c =>
        {
            Assert.Equal(new[] { "Ambiance|Track" }, Column(c, "SELECT Name || '|' || LibraryType FROM CategoryEntity"));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task Initialization_PurgesSceneTracksWithoutSceneOrWithoutTrack_Separately()
    {
        await WithLegacyDatabaseAsync(LegacyStructure + """
            ;
            CREATE TABLE TrackEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, Title VARCHAR, ImagePath VARCHAR, FilePath VARCHAR, Duration BIGINT, DefaultVolume FLOAT);
            INSERT INTO TrackEntity (Title, ImagePath, FilePath, Duration, DefaultVolume) VALUES ('Taverne', '', 'a.mp3', 0, 1);
            CREATE TABLE SceneTrackEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, SceneId INTEGER, TrackId INTEGER, Volume FLOAT, Position INTEGER, AutoPlay INTEGER);
            INSERT INTO SceneTrackEntity (SceneId, TrackId, Volume, Position, AutoPlay) VALUES (1, 1, 1, 0, 0), (999, 1, 1, 1, 0), (1, 999, 1, 2, 0)
            """, c =>
        {
            Assert.Equal(new[] { "1" }, Column(c, "SELECT CAST(Id AS TEXT) FROM SceneTrackEntity"));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task NewDatabase_CreatesEveryTable_AndReopensWithoutChange()
    {
        var path = Path.Combine(Path.GetTempPath(), $"resonance-tests-{Guid.NewGuid():N}.db3");
        var db = new AppDatabase(path);
        try
        {
            await db.Initialization;
            var tables = db.Connection.GetConnection()
                .QueryScalars<string>("SELECT name FROM sqlite_master WHERE type = 'table' AND name LIKE '%Entity' ORDER BY name");
            Assert.Equal(new[] { "CampaignEntity", "CategoryEntity", "SceneEntity", "SceneTrackEntity", "SessionEntity", "TrackEntity" }, tables);

            await db.Connection.InsertAsync(new CampaignEntity { Title = "A", Position = 3 });
            var reopened = new AppDatabase(path);
            await reopened.Initialization;

            Assert.Equal(3, (await reopened.Connection.Table<CampaignEntity>().FirstAsync()).Position);
        }
        finally
        {
            await db.Connection.CloseAsync();
            File.Delete(path);
        }
    }
}

public class LibraryDataServiceTests : DatabaseTestBase
{
    private LibraryDataService Service => new(Db);

    private static Track MakeTrack(string title, string category = "", string hash = "") => new()
    {
        Title = title,
        FilePath = $@"C:\tracks\{title}.mp3",
        Category = category,
        Hash = hash
    };

    [Fact]
    public async Task SaveTrack_AssignsId_UpdateKeepsSingleRow()
    {
        var track = MakeTrack("Tavern");
        await Service.SaveLibraryItemAsync(track);
        Assert.True(track.Id > 0);

        track.Title = "Tavern v2";
        await Service.SaveLibraryItemAsync(track);

        var all = await Service.GetAllItemsTypeAsync(typeof(Track));
        Assert.Single(all);
        Assert.Equal("Tavern v2", all[0].Title);
    }

    [Fact]
    public async Task GetItemsPage_PaginatesAndFiltersByCategory()
    {
        for (int i = 1; i <= 5; i++)
            await Service.SaveLibraryItemAsync(MakeTrack($"Music{i}", category: "Musique"));
        await Service.SaveLibraryItemAsync(MakeTrack("Ambient", category: "Ambiance"));

        var page = await Service.GetItemsPageAsync(typeof(Track), skip: 2, take: 2, category: "Musique");

        Assert.Equal(2, page.Count);
        Assert.Equal(new[] { "Music3", "Music4" }, page.Select(t => t.Title).ToArray());
    }

    [Fact]
    public async Task GetItemsPage_OrdersByCategory_ThenByInsertion()
    {
        await Service.SaveLibraryItemAsync(MakeTrack("B1", category: "B"));
        await Service.SaveLibraryItemAsync(MakeTrack("A1", category: "A"));
        await Service.SaveLibraryItemAsync(MakeTrack("B2", category: "B"));
        await Service.SaveLibraryItemAsync(MakeTrack("A2", category: "A"));
        await Service.SaveLibraryItemAsync(MakeTrack("N1"));

        var page = await Service.GetItemsPageAsync(typeof(Track), 0, 10);

        Assert.Equal(new[] { "N1", "A1", "A2", "B1", "B2" }, page.Select(t => t.Title).ToArray());
    }

    [Fact]
    public async Task FindTrackByHash_FindsDuplicate_ButExcludesSelf()
    {
        var track = MakeTrack("Original", hash: "AAA");
        await Service.SaveLibraryItemAsync(track);

        Assert.NotNull(await Service.FindTrackByHashAsync("AAA", excludeId: 0));
        Assert.Null(await Service.FindTrackByHashAsync("AAA", excludeId: track.Id));
        Assert.Null(await Service.FindTrackByHashAsync("BBB", excludeId: 0));
    }

    [Fact]
    public async Task UpdateTrackImagePath_OnlyTouchesImagePath_EvenIfInMemoryModelDiverged()
    {
        var track = MakeTrack("Tavern", category: "Musique", hash: "AAA");
        await Service.SaveLibraryItemAsync(track);

        // Simule une édition concurrente depuis une autre instance : la sauvegarde différée de la
        // pochette ne doit pas réintroduire l'ancien titre (c'est tout l'intérêt de l'UPDATE ciblé
        // par rapport à SaveLibraryItemAsync, qui réécrit la ligne entière).
        var edited = MakeTrack("Tavern renamed", category: "Ambiance", hash: "AAA");
        edited.Id = track.Id;
        await Service.SaveLibraryItemAsync(edited);

        await Service.UpdateTrackImagePathAsync(track.Id, @"C:\covers\tavern.jpg");

        var reloaded = (Track)(await Service.GetAllItemsTypeAsync(typeof(Track))).Single();
        Assert.Equal(@"C:\covers\tavern.jpg", reloaded.ImagePath);
        Assert.Equal("Tavern renamed", reloaded.Title);
        Assert.Equal("Ambiance", reloaded.Category);
    }

    [Fact]
    public async Task UpdateTrackImagePath_WithUnknownId_IsANoOp()
    {
        var track = MakeTrack("Tavern");
        await Service.SaveLibraryItemAsync(track);

        // Id 0 (modèle jamais persisté) ou inconnu : aucune ligne modifiée, aucune exception -
        // l'ancien SaveLibraryItemAsync aurait lui INSÉRÉ une track fantôme pour un Id à 0.
        await Service.UpdateTrackImagePathAsync(0, @"C:\covers\ghost.jpg");
        await Service.UpdateTrackImagePathAsync(9999, @"C:\covers\ghost.jpg");

        var reloaded = (Track)(await Service.GetAllItemsTypeAsync(typeof(Track))).Single();
        Assert.Equal(string.Empty, reloaded.ImagePath);
    }

    [Fact]
    public async Task DeleteItems_RemovesTracks_AndTheirSceneLinks()
    {
        var sceneService = new SceneDataService(Db);
        var track = MakeTrack("Doomed");
        await Service.SaveLibraryItemAsync(track);
        await sceneService.SaveSceneTrackAsync(new SceneTrack { SceneId = 1, Track = track });

        var deleted = await Service.DeleteItemsAsync(typeof(Track), new[] { track.Id });

        Assert.Single(deleted);
        Assert.Equal("Doomed", deleted[0].Title);
        Assert.Empty(await Service.GetAllItemsTypeAsync(typeof(Track)));
        Assert.Empty(await sceneService.GetSceneTracksAsync(1));
    }

    [Fact]
    public async Task GetAllReferencedFilePaths_IncludesTrackFilePathsAndImagePaths()
    {
        var track = MakeTrack("Tavern");
        track.ImagePath = @"C:\covers\tavern.jpg";
        await Service.SaveLibraryItemAsync(track);

        var referenced = await Service.GetAllReferencedFilePathsAsync();

        Assert.Contains(track.FilePath, referenced);
        Assert.Contains(track.ImagePath, referenced);
    }

    [Fact]
    public async Task GetAllReferencedFilePaths_KeepsSharedFile_ButDropsPathOnlyUsedByDeletedTrack()
    {
        // Deux tracks partagent le même fichier physique (dédup par hash à l'import) ; une
        // troisième a un fichier qui lui est propre. Reproduit exactement le garde-fou utilisé par
        // LibraryTrackViewModel.DeleteSelectedItems avant de supprimer un fichier du disque : ne
        // jamais l'effacer tant qu'une autre track vivante le référence encore.
        var shared1 = MakeTrack("Shared1"); shared1.FilePath = @"C:\tracks\shared.mp3";
        var shared2 = MakeTrack("Shared2"); shared2.FilePath = @"C:\tracks\shared.mp3";
        var unique = MakeTrack("Unique"); unique.FilePath = @"C:\tracks\unique.mp3";
        await Service.SaveLibraryItemAsync(shared1);
        await Service.SaveLibraryItemAsync(shared2);
        await Service.SaveLibraryItemAsync(unique);

        await Service.DeleteItemsAsync(typeof(Track), new[] { shared1.Id, unique.Id });

        var referenced = await Service.GetAllReferencedFilePathsAsync();

        Assert.Contains(@"C:\tracks\shared.mp3", referenced);
        Assert.DoesNotContain(@"C:\tracks\unique.mp3", referenced);
    }

    [Fact]
    public async Task EnsureCategory_IsIdempotent()
    {
        await Service.EnsureCategoryAsync(typeof(Track), "Musique");
        await Service.EnsureCategoryAsync(typeof(Track), "Musique");

        Assert.Equal(new[] { "Musique" }, await Service.GetCategoryNamesAsync(typeof(Track)));
    }

    [Fact]
    public async Task RenameCategory_RetagsTracks_AndMergesIntoExistingTarget()
    {
        await Service.EnsureCategoryAsync(typeof(Track), "Zik");
        await Service.EnsureCategoryAsync(typeof(Track), "Musique");
        var track = MakeTrack("Song", category: "Zik");
        await Service.SaveLibraryItemAsync(track);

        await Service.RenameCategoryAsync(typeof(Track), "Zik", "Musique");

        // Fusion : pas de doublon de catégorie, et la track suit.
        Assert.Equal(new[] { "Musique" }, await Service.GetCategoryNamesAsync(typeof(Track)));
        var loaded = (await Service.GetAllItemsTypeAsync(typeof(Track))).OfType<Track>().Single();
        Assert.Equal("Musique", loaded.Category);
    }

    [Fact]
    public async Task DeleteCategory_DetachesTracks_WithoutDeletingThem()
    {
        await Service.EnsureCategoryAsync(typeof(Track), "Temp");
        var track = MakeTrack("Kept", category: "Temp");
        await Service.SaveLibraryItemAsync(track);

        await Service.DeleteCategoryAsync(typeof(Track), "Temp");

        Assert.Empty(await Service.GetCategoryNamesAsync(typeof(Track)));
        var loaded = (await Service.GetAllItemsTypeAsync(typeof(Track))).OfType<Track>().Single();
        Assert.Equal(string.Empty, loaded.Category);
    }

    [Fact]
    public async Task DeleteCategory_LeavesTracksOfOtherCategoriesAlone()
    {
        await Service.EnsureCategoryAsync(typeof(Track), "Temp");
        await Service.EnsureCategoryAsync(typeof(Track), "Musique");
        await Service.SaveLibraryItemAsync(MakeTrack("Detached", category: "Temp"));
        await Service.SaveLibraryItemAsync(MakeTrack("Untouched", category: "Musique"));

        await Service.DeleteCategoryAsync(typeof(Track), "Temp");

        Assert.Equal(new[] { "Musique" }, await Service.GetCategoryNamesAsync(typeof(Track)));
        var untouched = (await Service.GetAllItemsTypeAsync(typeof(Track))).OfType<Track>().Single(t => t.Title == "Untouched");
        Assert.Equal("Musique", untouched.Category);
    }

    [Fact]
    public async Task RenameCategory_ToNewName_RenamesInPlace_AndRetagsOnlyItsTracks()
    {
        await Service.EnsureCategoryAsync(typeof(Track), "Zik");
        await Service.EnsureCategoryAsync(typeof(Track), "Ambiance");
        await Service.SaveLibraryItemAsync(MakeTrack("Song", category: "Zik"));
        await Service.SaveLibraryItemAsync(MakeTrack("Rain", category: "Ambiance"));

        await Service.RenameCategoryAsync(typeof(Track), "Zik", "Musique");

        Assert.Equal(new[] { "Ambiance", "Musique" }, await Service.GetCategoryNamesAsync(typeof(Track)));
        var tracks = (await Service.GetAllItemsTypeAsync(typeof(Track))).OfType<Track>().ToList();
        Assert.Equal("Musique", tracks.Single(t => t.Title == "Song").Category);
        Assert.Equal("Ambiance", tracks.Single(t => t.Title == "Rain").Category);
    }

    [Fact]
    public async Task RenameCategory_UnknownName_ChangesNothing()
    {
        await Service.SaveLibraryItemAsync(MakeTrack("Song", category: "Ghost"));

        await Service.RenameCategoryAsync(typeof(Track), "Ghost", "Musique");

        var loaded = (await Service.GetAllItemsTypeAsync(typeof(Track))).OfType<Track>().Single();
        Assert.Equal("Ghost", loaded.Category);
    }

    [Fact]
    public async Task DeleteLibraryItem_Track_RemovesItsSceneLinks_ButNotOtherTracksLinks()
    {
        var sceneService = new SceneDataService(Db);
        var doomed = MakeTrack("Doomed");
        var kept = MakeTrack("Kept");
        await Service.SaveLibraryItemAsync(doomed);
        await Service.SaveLibraryItemAsync(kept);
        await sceneService.SaveSceneTrackAsync(new SceneTrack { SceneId = 1, Track = doomed });
        await sceneService.SaveSceneTrackAsync(new SceneTrack { SceneId = 1, Track = kept });

        await Service.DeleteLibraryItem(doomed);

        // Vérifié directement en base : GetSceneTracksAsync masquait déjà les liens orphelins.
        var links = await Db.Connection.Table<SceneTrackEntity>().ToListAsync();
        Assert.Equal(kept.Id, links.Single().TrackId);
    }

    [Fact]
    public async Task DeleteAllTracks_RemovesTracksAndSceneLinks_AndReturnsThem()
    {
        var sceneService = new SceneDataService(Db);
        var t1 = MakeTrack("One");
        var t2 = MakeTrack("Two");
        await Service.SaveLibraryItemAsync(t1);
        await Service.SaveLibraryItemAsync(t2);
        await sceneService.SaveSceneTrackAsync(new SceneTrack { SceneId = 1, Track = t1 });

        var deleted = await Service.DeleteAllTracksAsync();

        Assert.Equal(new[] { "One", "Two" }, deleted.Select(t => t.Title).OrderBy(t => t).ToArray());
        Assert.Equal(0, await Db.Connection.Table<TrackEntity>().CountAsync());
        Assert.Equal(0, await Db.Connection.Table<SceneTrackEntity>().CountAsync());
    }

    // --- Tests ajoutés pour les mutants survivants de Stryker ---

    [Fact]
    public async Task DeleteLibraryItem_RemovesTheTrackItself()
    {
        var track = MakeTrack("Doomed");
        await Service.SaveLibraryItemAsync(track);

        await Service.DeleteLibraryItem(track);

        Assert.Empty(await Service.GetAllItemsTypeAsync(typeof(Track)));
    }

    [Fact]
    public async Task OtherLibraryTypes_ReturnAndDeleteNothing()
    {
        // Seules les pistes existent (les sorts ont été retirés) : un autre type ne touche à rien.
        var track = MakeTrack("Pluie");
        await Service.SaveLibraryItemAsync(track);

        Assert.Empty(await Service.GetAllItemsTypeAsync(typeof(LibraryItem)));
        Assert.Empty(await Service.GetItemIdsAsync(typeof(LibraryItem), null));
        Assert.Empty(await Service.GetItemsPageAsync(typeof(LibraryItem), 0, 10));
        Assert.Empty(await Service.DeleteItemsAsync(typeof(LibraryItem), new[] { track.Id }));
        Assert.Single(await Service.GetAllItemsTypeAsync(typeof(Track)));
    }

    [Fact]
    public async Task DeleteItems_RemovesTheSceneLinksOfDeletedTracks_FromTheDatabase()
    {
        // GetSceneTracksAsync ignore déjà les liens vers une piste absente : on vérifie la table elle-même.
        var sceneService = new SceneDataService(Db);
        var doomed = MakeTrack("Doomed");
        var kept = MakeTrack("Kept");
        await Service.SaveLibraryItemAsync(doomed);
        await Service.SaveLibraryItemAsync(kept);
        await sceneService.SaveSceneTrackAsync(new SceneTrack { SceneId = 1, Track = doomed });
        await sceneService.SaveSceneTrackAsync(new SceneTrack { SceneId = 1, Track = kept });

        await Service.DeleteItemsAsync(typeof(Track), new[] { doomed.Id });

        var links = await Db.Connection.Table<SceneTrackEntity>().ToListAsync();
        Assert.Equal(kept.Id, links.Single().TrackId);
    }

    [Fact]
    public async Task GetItemIds_FiltersTracksByCategory()
    {
        var ambiance = MakeTrack("Pluie", category: "Ambiance");
        var music = MakeTrack("Thème", category: "Musique");
        await Service.SaveLibraryItemAsync(ambiance);
        await Service.SaveLibraryItemAsync(music);

        Assert.Equal(new[] { ambiance.Id, music.Id }, await Service.GetItemIdsAsync(typeof(Track), null));
        Assert.Equal(new[] { ambiance.Id }, await Service.GetItemIdsAsync(typeof(Track), "Ambiance"));
    }

    [Fact]
    public async Task Search_FindsTracksByPartOfTheirTitle_IgnoringCase_AndCombinesWithTheCategory()
    {
        var rain = MakeTrack("Pluie sur la Taverne", category: "Ambiance");
        var tavernTheme = MakeTrack("Thème de la taverne", category: "Musique");
        var forest = MakeTrack("Forêt la nuit", category: "Ambiance");
        foreach (var t in new[] { rain, tavernTheme, forest })
            await Service.SaveLibraryItemAsync(t);

        var page = await Service.GetItemsPageAsync(typeof(Track), 0, 10, category: null, search: "  TAVERNE ");
        Assert.Equal(new[] { rain.Id, tavernTheme.Id }, page.Select(t => t.Id).Order());

        var inCategory = await Service.GetItemsPageAsync(typeof(Track), 0, 10, category: "Ambiance", search: "taverne");
        Assert.Equal(rain.Id, inCategory.Single().Id);

        Assert.Equal(new[] { rain.Id, tavernTheme.Id }, (await Service.GetItemIdsAsync(typeof(Track), null, "taverne")).Order());
        Assert.Equal(new[] { rain.Id }, await Service.GetItemIdsAsync(typeof(Track), "Ambiance", "taverne"));
    }

    [Theory]
    [InlineData("évocation")]
    [InlineData("EVOCATION")]
    [InlineData("Évoc")]
    public async Task Search_IgnoresAccentsAndCase(string search)
    {
        var evocation = MakeTrack("Écho d'Évocation");
        await Service.SaveLibraryItemAsync(evocation);
        await Service.SaveLibraryItemAsync(MakeTrack("Forêt"));

        var page = await Service.GetItemsPageAsync(typeof(Track), 0, 10, search: search);

        Assert.Equal(evocation.Id, page.Single().Id);
    }

    [Fact]
    public async Task Search_FollowsARenamedTrack()
    {
        var track = MakeTrack("Ancien titre");
        await Service.SaveLibraryItemAsync(track);

        track.Title = "Nouvelle forêt";
        await Service.SaveLibraryItemAsync(track);

        Assert.Single(await Service.GetItemsPageAsync(typeof(Track), 0, 10, search: "foret"));
        Assert.Empty(await Service.GetItemsPageAsync(typeof(Track), 0, 10, search: "ancien"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Search_WithBlankText_ReturnsEverything(string? search)
    {
        await Service.SaveLibraryItemAsync(MakeTrack("A"));
        await Service.SaveLibraryItemAsync(MakeTrack("B"));

        Assert.Equal(2, (await Service.GetItemsPageAsync(typeof(Track), 0, 10, search: search)).Count);
        Assert.Equal(2, (await Service.GetItemIdsAsync(typeof(Track), null, search)).Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EnsureCategory_WithBlankName_CreatesNothing(string name)
    {
        await Service.EnsureCategoryAsync(typeof(Track), name);

        Assert.Empty(await Service.GetCategoryNamesAsync(typeof(Track)));
    }
}

public class AppDatabaseSeedTests : DatabaseTestBase
{
    protected override IEnumerable<string> DefaultTrackCategories => new[] { "Musique", "Ambiance" };

    [Fact]
    public async Task FirstLaunch_SeedsDefaultTrackCategories()
    {
        var service = new LibraryDataService(Db);

        var categories = await service.GetCategoryNamesAsync(typeof(Track));

        Assert.Equal(new[] { "Ambiance", "Musique" }, categories); // tri alphabétique
    }
}
