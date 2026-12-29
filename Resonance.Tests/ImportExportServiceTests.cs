using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Resonance.Data;
using Resonance.Models;
using Resonance.Models.ImportExport;
using Resonance.Models.Library;
using Resonance.Services;

namespace Resonance.Tests;

/// <summary>Copie le fichier source dans un dossier de test dédié - joue le rôle du FileService MAUI.</summary>
public class FakeTrackFileStore : ITrackFileStore
{
    public string StorageDirectory { get; } = Path.Combine(Path.GetTempPath(), $"dmpack-tests-store-{Guid.NewGuid():N}");
    public List<string> CopiedFiles { get; } = new();

    public FakeTrackFileStore() => Directory.CreateDirectory(StorageDirectory);

    public string CopyTrackToLocal(string originalFilePath)
    {
        var dest = Path.Combine(StorageDirectory, Guid.NewGuid().ToString("N") + Path.GetExtension(originalFilePath));
        File.Copy(originalFilePath, dest);
        CopiedFiles.Add(dest);
        return dest;
    }

    public string ReserveTrackPath(string extension)
    {
        var dest = Path.Combine(StorageDirectory, Guid.NewGuid().ToString("N") + extension);
        CopiedFiles.Add(dest);
        return dest;
    }

    public void Dispose()
    {
        try { Directory.Delete(StorageDirectory, recursive: true); } catch { /* best effort */ }
    }
}

/// <summary>
/// Délègue à une vraie LibraryDataService mais fait échouer le prochain SaveLibraryItemAsync(Track) —
/// simule un échec de persistance survenant après une copie de fichier déjà réussie, pour vérifier
/// qu'ImportTrackAsync nettoie le fichier orphelin plutôt que de le laisser traîner sur disque.
/// </summary>
public class TrackSaveFailingLibraryDataService : ILibraryDataService
{
    private readonly LibraryDataService _inner;
    public bool FailNextTrackSave { get; set; }

    public TrackSaveFailingLibraryDataService(LibraryDataService inner) => _inner = inner;

    public Task SaveLibraryItemAsync(LibraryItem item)
    {
        if (FailNextTrackSave && item is Track)
        {
            FailNextTrackSave = false;
            throw new InvalidOperationException("Échec simulé de sauvegarde.");
        }
        return _inner.SaveLibraryItemAsync(item);
    }

    public Task DeleteLibraryItem(LibraryItem item) => _inner.DeleteLibraryItem(item);
    public Task<List<Track>> DeleteAllTracksAsync() => _inner.DeleteAllTracksAsync();
    public Task<List<int>> GetItemIdsAsync(Type currentLibraryType, string? category, string? search = null) => _inner.GetItemIdsAsync(currentLibraryType, category, search);
    public Task<List<LibraryItem>> DeleteItemsAsync(Type currentLibraryType, IEnumerable<int> ids) => _inner.DeleteItemsAsync(currentLibraryType, ids);
    public Task<List<LibraryItem>> GetAllItemsTypeAsync(Type currentLibraryType) => _inner.GetAllItemsTypeAsync(currentLibraryType);
    public Task<List<LibraryItem>> GetItemsPageAsync(Type currentLibraryType, int skip, int take, string? category = null, string? search = null) => _inner.GetItemsPageAsync(currentLibraryType, skip, take, category, search);
    public Task<Track?> FindTrackByHashAsync(string hash, int excludeId) => _inner.FindTrackByHashAsync(hash, excludeId);
    public Task UpdateTrackImagePathAsync(int trackId, string imagePath) => _inner.UpdateTrackImagePathAsync(trackId, imagePath);
    public Task<int> CountTracksWithFilePathAsync(string filePath, int excludeId) => _inner.CountTracksWithFilePathAsync(filePath, excludeId);
    public Task<HashSet<string>> GetAllReferencedFilePathsAsync() => _inner.GetAllReferencedFilePathsAsync();
    public Task<List<string>> GetCategoryNamesAsync(Type currentLibraryType) => _inner.GetCategoryNamesAsync(currentLibraryType);
    public Task EnsureCategoryAsync(Type currentLibraryType, string name) => _inner.EnsureCategoryAsync(currentLibraryType, name);
    public Task RenameCategoryAsync(Type currentLibraryType, string oldName, string newName) => _inner.RenameCategoryAsync(currentLibraryType, oldName, newName);
    public Task DeleteCategoryAsync(Type currentLibraryType, string name) => _inner.DeleteCategoryAsync(currentLibraryType, name);
}

/// <summary>
/// Délègue tout à un vrai ISceneDataService mais annule le jeton juste après la première campagne ou
/// scène libre créée : simule l'utilisateur qui annule pendant la création des campagnes ou des scènes libres.
/// </summary>
public class CancellingSceneDataService : ISceneDataService
{
    private readonly ISceneDataService _inner;
    private readonly CancellationTokenSource _cancellation;

    public CancellingSceneDataService(ISceneDataService inner, CancellationTokenSource cancellation)
    {
        _inner = inner;
        _cancellation = cancellation;
    }

    public async Task SaveCampaignAsync(Campaign campaign)
    {
        await _inner.SaveCampaignAsync(campaign);
        _cancellation.Cancel();
    }

    public async Task<Scene> CreateFreeSceneAsync(string title, string icon, bool isFavorite)
    {
        var scene = await _inner.CreateFreeSceneAsync(title, icon, isFavorite);
        _cancellation.Cancel();
        return scene;
    }

    public Task<List<Campaign>> GetCampaignsAsync() => _inner.GetCampaignsAsync();
    public Task DeleteCampaignAsync(Campaign campaign) => _inner.DeleteCampaignAsync(campaign);
    public Task ReorderCampaignsAsync(List<int> orderedCampaignIds) => _inner.ReorderCampaignsAsync(orderedCampaignIds);
    public Task<List<Session>> GetSessionsAsync(int campaignId) => _inner.GetSessionsAsync(campaignId);
    public Task SaveSessionAsync(Session session) => _inner.SaveSessionAsync(session);
    public Task DeleteSessionAsync(Session session) => _inner.DeleteSessionAsync(session);
    public Task ReorderSessionsAsync(List<int> orderedSessionIds) => _inner.ReorderSessionsAsync(orderedSessionIds);
    public Task<List<Scene>> GetScenesAsync(int sessionId) => _inner.GetScenesAsync(sessionId);
    public Task SaveSceneAsync(Scene scene) => _inner.SaveSceneAsync(scene);
    public Task DeleteSceneAsync(Scene scene) => _inner.DeleteSceneAsync(scene);
    public Task ReorderScenesAsync(List<int> orderedSceneIds) => _inner.ReorderScenesAsync(orderedSceneIds);
    public Task<Scene> GetOrCreateOrphanSceneAsync() => _inner.GetOrCreateOrphanSceneAsync();
    public Task<List<Scene>> GetFreeScenesAsync() => _inner.GetFreeScenesAsync();
    public Task<List<Scene>> GetExportableFreeScenesAsync() => _inner.GetExportableFreeScenesAsync();
    public Task<(int Loops, int OneShots)> GetSceneTrackKindCountsAsync(int sceneId) => _inner.GetSceneTrackKindCountsAsync(sceneId);
    public Task<List<SceneTrack>> GetSceneTracksAsync(int sceneId) => _inner.GetSceneTracksAsync(sceneId);
    public Task SaveSceneTrackAsync(SceneTrack sceneTrack) => _inner.SaveSceneTrackAsync(sceneTrack);
    public Task DeleteSceneTrackAsync(SceneTrack sceneTrack) => _inner.DeleteSceneTrackAsync(sceneTrack);
    public Task UpdateSceneTrackAsync(int sceneTrackId, double volume, bool isLooping, bool autoPlay, bool fadeIn, bool fadeOut, bool isOneShot) => _inner.UpdateSceneTrackAsync(sceneTrackId, volume, isLooping, autoPlay, fadeIn, fadeOut, isOneShot);
    public Task UpdateSceneTrackSettingsAsync(int sceneTrackId, double volume, bool isLooping, bool fadeIn, bool fadeOut) => _inner.UpdateSceneTrackSettingsAsync(sceneTrackId, volume, isLooping, fadeIn, fadeOut);
    public Task UpdateSceneTrackVolumeAsync(int sceneTrackId, float volume) => _inner.UpdateSceneTrackVolumeAsync(sceneTrackId, volume);
    public Task ReorderSceneTracksAsync(List<int> orderedSceneTrackIds) => _inner.ReorderSceneTracksAsync(orderedSceneTrackIds);
}

/// <summary>Construit un WAV PCM silencieux minimal mais réellement décodable par TagLibSharp.</summary>
public static class TestAudioFile
{
    public static void WriteSilentWav(string path, double durationSeconds = 0.3)
    {
        const int sampleRate = 8000;
        const short bitsPerSample = 16;
        const short numChannels = 1;
        var data = new byte[(int)(sampleRate * durationSeconds) * numChannels * (bitsPerSample / 8)];

        var byteRate = sampleRate * numChannels * bitsPerSample / 8;
        var blockAlign = (short)(numChannels * bitsPerSample / 8);
        var chunkSize = 36 + data.Length;

        using var fs = File.Create(path);
        using var bw = new BinaryWriter(fs);
        bw.Write("RIFF"u8.ToArray());
        bw.Write(chunkSize);
        bw.Write("WAVE"u8.ToArray());
        bw.Write("fmt "u8.ToArray());
        bw.Write(16);
        bw.Write((short)1);
        bw.Write(numChannels);
        bw.Write(sampleRate);
        bw.Write(byteRate);
        bw.Write(blockAlign);
        bw.Write(bitsPerSample);
        bw.Write("data"u8.ToArray());
        bw.Write(data.Length);
        bw.Write(data);
    }
}

/// <summary>Une base SQLite temporaire + ses services, prête pour l'export ou l'import.</summary>
public sealed class ImportExportTestContext : IAsyncDisposable
{
    public required AppDatabase Db { get; init; }
    public required SceneDataService Scenes { get; init; }
    public required LibraryDataService Library { get; init; }
    public required FakeTrackFileStore Store { get; init; }
    public required ImportExportService Service { get; init; }
    public required string DbPath { get; init; }

    public static async Task<ImportExportTestContext> CreateAsync()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dmpack-tests-{Guid.NewGuid():N}.db3");
        var db = new AppDatabase(path);
        await db.Initialization;
        var scenes = new SceneDataService(db);
        var library = new LibraryDataService(db);
        var store = new FakeTrackFileStore();
        return new ImportExportTestContext
        {
            Db = db,
            Scenes = scenes,
            Library = library,
            Store = store,
            Service = new ImportExportService(scenes, library, store),
            DbPath = path
        };
    }

    public async ValueTask DisposeAsync()
    {
        await Db.Connection.CloseAsync();
        try { File.Delete(DbPath); } catch { /* best effort */ }
        Store.Dispose();
    }
}

public class ImportExportServiceTests : IDisposable
{
    private readonly List<string> _tempAudioFiles = new();

    private string CreateWavFile(double durationSeconds = 0.3)
    {
        var path = Path.Combine(Path.GetTempPath(), $"dmpack-tests-audio-{Guid.NewGuid():N}.wav");
        TestAudioFile.WriteSilentWav(path, durationSeconds);
        _tempAudioFiles.Add(path);
        return path;
    }

    public void Dispose()
    {
        foreach (var path in _tempAudioFiles)
        {
            try { File.Delete(path); } catch { /* best effort */ }
        }
    }

    [Fact]
    public async Task ExportImport_StructureOnly_RecreatesHierarchy_WithoutTouchingAudio()
    {
        await using var ctx = await ImportExportTestContext.CreateAsync();

        var campaign = new Campaign { Title = "Curse of Strahd" };
        await ctx.Scenes.SaveCampaignAsync(campaign);
        var session = new Session { CampaignId = campaign.Id, Title = "Chapitre 1" };
        await ctx.Scenes.SaveSessionAsync(session);
        var scene = new Scene { SessionId = session.Id, Title = "Taverne" };
        await ctx.Scenes.SaveSceneAsync(scene);

        using var zipStream = new MemoryStream();
        await ctx.Service.ExportAsync(new ExportRequest { Level = ExportLevel.StructureOnly, CampaignId = campaign.Id }, zipStream);

        zipStream.Position = 0;
        var result = await ctx.Service.ImportAsync(zipStream);

        Assert.Equal(1, result.CampaignsImported);
        Assert.Equal(0, result.TracksCopied);
        Assert.Equal(0, result.TracksReused);

        var allCampaigns = await ctx.Scenes.GetCampaignsAsync();
        Assert.Equal(2, allCampaigns.Count);
        var imported = allCampaigns.Single(c => c.Id != campaign.Id);
        Assert.Equal("Curse of Strahd", imported.Title);

        var importedSessions = await ctx.Scenes.GetSessionsAsync(imported.Id);
        var importedScenes = await ctx.Scenes.GetScenesAsync(importedSessions.Single().Id);
        Assert.Equal("Taverne", importedScenes.Single().Title);
        Assert.Empty(await ctx.Scenes.GetSceneTracksAsync(importedScenes.Single().Id));
    }

    [Fact]
    public async Task ExportImport_StructureWithChannels_SameLibrary_ReusesExistingTrackByHash()
    {
        await using var ctx = await ImportExportTestContext.CreateAsync();
        var wavPath = CreateWavFile();

        var track = new Track { Title = "Pluie", FilePath = wavPath, Hash = TrackTagHelper.ComputeSha256(wavPath) };
        await ctx.Library.SaveLibraryItemAsync(track);

        var campaign = new Campaign { Title = "C" };
        await ctx.Scenes.SaveCampaignAsync(campaign);
        var session = new Session { CampaignId = campaign.Id, Title = "S" };
        await ctx.Scenes.SaveSessionAsync(session);
        var scene = new Scene { SessionId = session.Id, Title = "Scene" };
        await ctx.Scenes.SaveSceneAsync(scene);
        await ctx.Scenes.SaveSceneTrackAsync(new SceneTrack
        {
            SceneId = scene.Id,
            Track = track,
            Position = 2,
            Volume = 0.42,
            AutoPlay = true,
            IsLooping = false,
            FadeIn = true,
            FadeOut = false,
            IsOneShot = true
        });

        using var zipStream = new MemoryStream();
        await ctx.Service.ExportAsync(new ExportRequest { Level = ExportLevel.StructureWithChannels, CampaignId = campaign.Id }, zipStream);

        zipStream.Position = 0;
        var result = await ctx.Service.ImportAsync(zipStream);

        Assert.Equal(1, result.TracksReused);
        Assert.Equal(0, result.TracksCopied);
        Assert.Empty(ctx.Store.CopiedFiles);

        // La bibliothèque ne contient toujours qu'une seule track (dédup par hash).
        Assert.Single(await ctx.Library.GetAllItemsTypeAsync(typeof(Track)));

        var importedCampaign = (await ctx.Scenes.GetCampaignsAsync()).Single(c => c.Id != campaign.Id);
        var importedSession = (await ctx.Scenes.GetSessionsAsync(importedCampaign.Id)).Single();
        var importedScene = (await ctx.Scenes.GetScenesAsync(importedSession.Id)).Single();
        var importedSceneTrack = (await ctx.Scenes.GetSceneTracksAsync(importedScene.Id)).Single();

        Assert.Equal(track.Id, importedSceneTrack.Track.Id);
        Assert.Equal(0.42, importedSceneTrack.Volume);
        Assert.True(importedSceneTrack.AutoPlay);
        Assert.False(importedSceneTrack.IsLooping);
        Assert.True(importedSceneTrack.FadeIn);
        Assert.False(importedSceneTrack.FadeOut);
        Assert.True(importedSceneTrack.IsOneShot);
    }

    [Fact]
    public async Task ExportImport_StructureWithChannels_DifferentLibrary_CopiesFile_AndDedupsOnReimport()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var wavPath = CreateWavFile();

        var track = new Track { Title = "Orage", FilePath = wavPath, Hash = TrackTagHelper.ComputeSha256(wavPath) };
        await source.Library.SaveLibraryItemAsync(track);

        var campaign = new Campaign { Title = "C" };
        await source.Scenes.SaveCampaignAsync(campaign);
        var session = new Session { CampaignId = campaign.Id, Title = "S" };
        await source.Scenes.SaveSessionAsync(session);
        var scene = new Scene { SessionId = session.Id, Title = "Scene" };
        await source.Scenes.SaveSceneAsync(scene);
        await source.Scenes.SaveSceneTrackAsync(new SceneTrack { SceneId = scene.Id, Track = track });

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.StructureWithChannels, CampaignId = campaign.Id }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();

        zipStream.Position = 0;
        var firstImport = await dest.Service.ImportAsync(zipStream);
        Assert.Equal(1, firstImport.TracksCopied);
        Assert.Equal(0, firstImport.TracksReused);
        Assert.Single(dest.Store.CopiedFiles);
        Assert.True(File.Exists(dest.Store.CopiedFiles[0]));

        // Réimporter le même fichier ne doit pas dupliquer la track côté destination.
        zipStream.Position = 0;
        var secondImport = await dest.Service.ImportAsync(zipStream);
        Assert.Equal(0, secondImport.TracksCopied);
        Assert.Equal(1, secondImport.TracksReused);
        Assert.Single(dest.Store.CopiedFiles);

        Assert.Single(await dest.Library.GetAllItemsTypeAsync(typeof(Track)));
        Assert.Equal(2, (await dest.Scenes.GetCampaignsAsync()).Count);
    }

    [Fact]
    public async Task ExportImport_AudioLibraryOnly_ImportsAllTracks_WithoutCampaigns()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var track1 = new Track { Title = "T1", FilePath = CreateWavFile(0.2) };
        track1.Hash = TrackTagHelper.ComputeSha256(track1.FilePath);
        var track2 = new Track { Title = "T2", FilePath = CreateWavFile(0.4) };
        track2.Hash = TrackTagHelper.ComputeSha256(track2.FilePath);
        await source.Library.SaveLibraryItemAsync(track1);
        await source.Library.SaveLibraryItemAsync(track2);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.AudioLibraryOnly }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream);

        Assert.Equal(0, result.CampaignsImported);
        Assert.Equal(2, result.TracksCopied);
        Assert.Equal(2, (await dest.Library.GetAllItemsTypeAsync(typeof(Track))).Count);
        Assert.Empty(await dest.Scenes.GetCampaignsAsync());
    }

    [Fact]
    public async Task ExportImport_PreservesOriginalTrackOrder()
    {
        // La phase de vérification de décodabilité (ImportTracksAsync) tourne en parallèle : un
        // ConcurrentBag y écrivait autrefois les résultats dans un ordre dépendant du hasard de la
        // concurrence, mélangeant l'ordre de sauvegarde (donc des Id, dont dépend l'affichage de la
        // bibliothèque) par rapport au manifeste d'origine. 12 pistes pour donner une vraie chance
        // aux 4 tâches parallèles de se terminer dans le désordre si la régression revenait.
        await using var source = await ImportExportTestContext.CreateAsync();
        var titles = new List<string>();
        for (int i = 0; i < 12; i++)
        {
            var title = $"Track {i:D2}";
            titles.Add(title);
            var wavPath = CreateWavFile(0.1);
            var track = new Track { Title = title, FilePath = wavPath, Hash = TrackTagHelper.ComputeSha256(wavPath) };
            await source.Library.SaveLibraryItemAsync(track);
        }

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.AudioLibraryOnly }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream);

        Assert.Equal(titles, result.ImportedTracks.Select(t => t.Title).ToList());
    }

    [Fact]
    public async Task ExportImport_AudioLibraryOnly_RegistersCustomTrackCategory()
    {
        // manifest.Library.Categories n'est rempli qu'en FullBackup : ce niveau d'export est
        // justement celui qui ne passe pas par là, pour vérifier que la catégorie custom d'une
        // track est quand même enregistrée (et pas juste posée en texte sur la track importée).
        await using var source = await ImportExportTestContext.CreateAsync();
        var wavPath = CreateWavFile();
        var track = new Track { Title = "Machin", Category = "Bidule", FilePath = wavPath, Hash = TrackTagHelper.ComputeSha256(wavPath) };
        await source.Library.SaveLibraryItemAsync(track);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.AudioLibraryOnly }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream);

        Assert.Equal(1, result.TracksCopied);
        var imported = (await dest.Library.GetAllItemsTypeAsync(typeof(Track))).OfType<Track>().Single();
        Assert.Equal("Bidule", imported.Category);
        Assert.Contains("Bidule", await dest.Library.GetCategoryNamesAsync(typeof(Track)));
    }

    [Fact]
    public async Task ExportImport_FullBackup_IncludesAllCampaignsAndLibrary()
    {
        await using var source = await ImportExportTestContext.CreateAsync();

        var c1 = new Campaign { Title = "C1" };
        await source.Scenes.SaveCampaignAsync(c1);
        await source.Scenes.SaveSessionAsync(new Session { CampaignId = c1.Id, Title = "S1" });
        var c2 = new Campaign { Title = "C2" };
        await source.Scenes.SaveCampaignAsync(c2);
        await source.Scenes.SaveSessionAsync(new Session { CampaignId = c2.Id, Title = "S2" });

        await source.Library.EnsureCategoryAsync(typeof(Track), "Ambiance");

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.FullBackup }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream);

        Assert.Equal(2, result.CampaignsImported);
        Assert.Contains("Ambiance", await dest.Library.GetCategoryNamesAsync(typeof(Track)));
    }

    [Fact]
    public async Task Import_RejectsEntryWithPathOutsideExpectedLayout()
    {
        using var zipStream = new MemoryStream();
        using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var evil = zip.CreateEntry("../../evil.txt", CompressionLevel.NoCompression);
            using var s = evil.Open();
            s.Write(Encoding.UTF8.GetBytes("payload"));
        }

        await using var ctx = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        await Assert.ThrowsAsync<InvalidDataException>(() => ctx.Service.ImportAsync(zipStream));
    }

    /// <summary>Écrit manifest.json + une signature manifest.sig valide, comme le ferait un vrai export.</summary>
    private static void WriteSignedManifest(ZipArchive zip, ExportManifest manifest) =>
        WriteSignedManifest(zip, JsonSerializer.SerializeToUtf8Bytes(manifest));

    private static void WriteSignedManifest(ZipArchive zip, byte[] manifestBytes)
    {
        var manifestEntry = zip.CreateEntry("manifest.json", CompressionLevel.Optimal);
        using (var s = manifestEntry.Open())
            s.Write(manifestBytes);

        var signatureEntry = zip.CreateEntry("manifest.sig", CompressionLevel.Optimal);
        using (var s = signatureEntry.Open())
            s.Write(Encoding.ASCII.GetBytes(Convert.ToHexString(ImportExportService.ComputeManifestSignature(manifestBytes))));
    }

    [Fact]
    public async Task Import_RejectsManifestWithUnsupportedFormatVersion()
    {
        using var zipStream = new MemoryStream();
        using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteSignedManifest(zip, new ExportManifest { FormatVersion = 99, ExportLevel = 1 });
        }

        await using var ctx = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        await Assert.ThrowsAsync<InvalidDataException>(() => ctx.Service.ImportAsync(zipStream));
    }

    [Fact]
    public async Task Import_RejectsManifestTamperedAfterSigning()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var campaign = new Campaign { Title = "Original" };
        await source.Scenes.SaveCampaignAsync(campaign);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.StructureOnly, CampaignId = campaign.Id }, zipStream);

        // Modifie manifest.json après coup (ex. via un logiciel de zip) sans recalculer manifest.sig :
        // c'est exactement ce que la signature doit détecter. Flux redimensionnable (contrairement à
        // MemoryStream(byte[])) car le nouveau titre peut agrandir l'archive.
        using var tampered = new MemoryStream();
        zipStream.Position = 0;
        zipStream.CopyTo(tampered);
        using (var zip = new ZipArchive(tampered, ZipArchiveMode.Update, leaveOpen: true))
        {
            var manifestEntry = zip.GetEntry("manifest.json")!;
            ExportManifest manifest;
            using (var s = manifestEntry.Open())
                manifest = (await JsonSerializer.DeserializeAsync<ExportManifest>(s))!;
            manifest.Campaigns[0].Title = "Titre modifié après signature";

            manifestEntry.Delete();
            var replacement = zip.CreateEntry("manifest.json", CompressionLevel.Optimal);
            using var w = replacement.Open();
            await JsonSerializer.SerializeAsync(w, manifest);
        }

        await using var dest = await ImportExportTestContext.CreateAsync();
        tampered.Position = 0;
        await Assert.ThrowsAsync<InvalidDataException>(() => dest.Service.ImportAsync(tampered));
    }

    [Fact]
    public async Task Import_RejectsEntryExceedingSizeCap()
    {
        using var zipStream = new MemoryStream();
        using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var hash = new string('a', 64);
            var entry = zip.CreateEntry($"tracks/{hash}.wav", CompressionLevel.Optimal);
            using (var entryStream = entry.Open())
            {
                // Zéros hautement compressibles : le zip reste petit sur disque/mémoire mais déclare
                // une taille décompressée qui dépasse le plafond anti zip-bomb du service (500 Mo).
                var buffer = new byte[1024 * 1024];
                const long targetBytes = 500L * 1024 * 1024 + (1024 * 1024);
                long written = 0;
                while (written < targetBytes)
                {
                    await entryStream.WriteAsync(buffer);
                    written += buffer.Length;
                }
            }

            // Manifeste signé et valide : seule la taille de l'entrée peut faire rejeter l'archive.
            WriteSignedManifest(zip, new ExportManifest { FormatVersion = 1, ExportLevel = 3 });
        }

        await using var ctx = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        await Assert.ThrowsAsync<InvalidDataException>(() => ctx.Service.ImportAsync(zipStream));
    }

    [Fact]
    public async Task Import_RejectsTrackWhoseContentDoesNotMatchDeclaredHash()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var wavPath = CreateWavFile();
        var track = new Track { Title = "X", FilePath = wavPath, Hash = TrackTagHelper.ComputeSha256(wavPath) };
        await source.Library.SaveLibraryItemAsync(track);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.AudioLibraryOnly }, zipStream);

        // Trafique le contenu de l'entrée audio (le nom, dérivé du hash déclaré, reste valide face au
        // pattern attendu — seul le contenu réel diverge du hash annoncé dans le manifeste).
        using var tamperedStream = new MemoryStream(zipStream.ToArray());
        using (var zip = new ZipArchive(tamperedStream, ZipArchiveMode.Update, leaveOpen: true))
        {
            var entry = zip.Entries.Single(e => e.FullName.StartsWith("tracks/"));
            var name = entry.FullName;
            entry.Delete();
            var replacement = zip.CreateEntry(name, CompressionLevel.NoCompression);
            using var s = replacement.Open();
            s.Write(Encoding.UTF8.GetBytes("ceci n'est pas le bon fichier audio"));
        }

        await using var dest = await ImportExportTestContext.CreateAsync();
        tamperedStream.Position = 0;
        var result = await dest.Service.ImportAsync(tamperedStream);

        Assert.Equal(1, result.TracksRejected);
        Assert.Equal(0, result.TracksCopied);
        Assert.Empty(await dest.Library.GetAllItemsTypeAsync(typeof(Track)));
    }

    [Fact]
    public async Task Import_CleansUpCopiedFile_WhenPersistingTrackFails()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var wavPath = CreateWavFile();
        var track = new Track { Title = "Fragile", FilePath = wavPath, Hash = TrackTagHelper.ComputeSha256(wavPath) };
        await source.Library.SaveLibraryItemAsync(track);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.AudioLibraryOnly }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        var failingLibrary = new TrackSaveFailingLibraryDataService(dest.Library) { FailNextTrackSave = true };
        var service = new ImportExportService(dest.Scenes, failingLibrary, dest.Store);

        zipStream.Position = 0;
        var result = await service.ImportAsync(zipStream);

        Assert.Equal(1, result.TracksRejected);
        Assert.Equal(1, result.TracksRejectedOther);
        Assert.Equal(0, result.TracksCopied);
        Assert.Single(dest.Store.CopiedFiles);
        Assert.False(File.Exists(dest.Store.CopiedFiles[0]));
    }

    [Fact]
    public async Task Import_CancelledWhileCreatingCampaigns_KeepsTracksAndTheFirstCampaign()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        await AddTrackAsync(source, "Taverne");
        await AddTrackAsync(source, "Orage");
        await source.Scenes.SaveCampaignAsync(new Campaign { Title = "C1" });
        await source.Scenes.SaveCampaignAsync(new Campaign { Title = "C2" });

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.FullBackup }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        using var cancellation = new CancellationTokenSource();
        var service = new ImportExportService(new CancellingSceneDataService(dest.Scenes, cancellation), dest.Library, dest.Store);

        zipStream.Position = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ImportAsync(zipStream, cancellationToken: cancellation.Token));

        Assert.Single(await dest.Scenes.GetCampaignsAsync());
        var importedTitles = (await dest.Library.GetAllItemsTypeAsync(typeof(Track))).Select(t => t.Title).Order();
        Assert.Equal(new[] { "Orage", "Taverne" }, importedTitles);
    }

    // --- Tests ajoutés pour les mutants survivants de Stryker ---

    /// <summary>Progression enregistrée de façon synchrone (Progress&lt;T&gt; passe par le pool de threads, dans le désordre).</summary>
    private sealed class RecordingProgress<T> : IProgress<T>
    {
        public List<T> Reports { get; } = new();
        public void Report(T value) { lock (Reports) Reports.Add(value); }
    }

    private async Task<Track> AddTrackAsync(ImportExportTestContext ctx, string title, string category = "", bool withHash = true)
    {
        var path = CreateWavFile();
        var track = new Track { Title = title, Category = category, FilePath = path, Hash = withHash ? TrackTagHelper.ComputeSha256(path) : "" };
        await ctx.Library.SaveLibraryItemAsync(track);
        return track;
    }

    private static async Task<ExportManifest> ReadManifestAsync(MemoryStream zipStream)
    {
        zipStream.Position = 0;
        using var zip = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);
        await using var s = zip.GetEntry("manifest.json")!.Open();
        return (await JsonSerializer.DeserializeAsync<ExportManifest>(s))!;
    }

    private static MemoryStream SignedArchive(ExportManifest manifest, params (string Name, byte[] Content)[] entries)
    {
        var zipStream = new MemoryStream();
        using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var s = zip.CreateEntry(name, CompressionLevel.NoCompression).Open();
                s.Write(content);
            }
            WriteSignedManifest(zip, manifest);
        }
        zipStream.Position = 0;
        return zipStream;
    }

    private static string Sha256Hex(byte[] content) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content));

    [Fact]
    public async Task FullBackup_KeepsChannels_AndUnusedTracks()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var used = await AddTrackAsync(source, "Utilisée");
        await AddTrackAsync(source, "Jamais utilisée");
        var campaign = new Campaign { Title = "C" };
        await source.Scenes.SaveCampaignAsync(campaign);
        var session = new Session { CampaignId = campaign.Id, Title = "Chapitre 1" };
        await source.Scenes.SaveSessionAsync(session);
        var scene = new Scene { SessionId = session.Id, Title = "Taverne" };
        await source.Scenes.SaveSceneAsync(scene);
        await source.Scenes.SaveSceneTrackAsync(new SceneTrack { SceneId = scene.Id, Track = used, Volume = 0.5 });

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.FullBackup }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream);

        Assert.Equal(2, result.TracksCopied);
        var importedSession = (await dest.Scenes.GetSessionsAsync((await dest.Scenes.GetCampaignsAsync()).Single().Id)).Single();
        Assert.Equal("Chapitre 1", importedSession.Title);
        var importedScene = (await dest.Scenes.GetScenesAsync(importedSession.Id)).Single();
        Assert.Equal("Utilisée", (await dest.Scenes.GetSceneTracksAsync(importedScene.Id)).Single().Track.Title);
    }

    /// <summary>Scène libre favorite « Taverne », avec un canal dont chaque réglage s'écarte de sa valeur par défaut. Rend la piste du canal.</summary>
    private async Task<Track> AddTavernFreeSceneAsync(ImportExportTestContext ctx)
    {
        var track = await AddTrackAsync(ctx, "Brouhaha");
        var scene = await ctx.Scenes.CreateFreeSceneAsync("Taverne", "tavern", isFavorite: true);
        await ctx.Scenes.SaveSceneTrackAsync(new SceneTrack
        {
            SceneId = scene.Id,
            Track = track,
            Volume = 0.4,
            Position = 2,
            AutoPlay = true,
            IsLooping = false,
            FadeIn = true,
            FadeOut = true,
            IsOneShot = true
        });
        return track;
    }

    [Fact]
    public async Task FullBackup_WritesFreeScenes_WithIconFavoriteAndChannels()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var track = await AddTavernFreeSceneAsync(source);
        await source.Scenes.CreateFreeSceneAsync("Forêt", "tavern", isFavorite: false);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.FullBackup }, zipStream);

        var manifest = await ReadManifestAsync(zipStream);
        Assert.Equal(1, manifest.FormatVersion);
        Assert.Equal(new[] { "Taverne", "Forêt" }, manifest.FreeScenes.Select(s => s.Title));
        var freeScene = manifest.FreeScenes[0];
        Assert.Equal("tavern", freeScene.Icon);
        Assert.True(freeScene.IsFavorite);
        var channel = Assert.Single(freeScene.SceneTracks);
        Assert.Equal(track.Id, channel.TrackId);
        Assert.Equal(0.4, channel.Volume);
        Assert.Equal(2, channel.Position);
        Assert.True(channel.AutoPlay);
        Assert.False(channel.IsLooping);
        Assert.True(channel.FadeIn);
        Assert.True(channel.FadeOut);
        Assert.True(channel.IsOneShot);
    }

    [Fact]
    public async Task ExportImport_FullBackup_RestoresFreeScenes()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        await AddTavernFreeSceneAsync(source);
        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.FullBackup }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream);

        Assert.Equal(1, result.FreeScenesImported);
        var scene = Assert.Single(await dest.Scenes.GetScenesAsync(SceneDataService.OrphanSceneSessionId));
        Assert.Equal("Taverne", scene.Title);
        Assert.Equal("tavern", scene.Icon);
        Assert.True(scene.IsFavorite);
        var channel = Assert.Single(await dest.Scenes.GetSceneTracksAsync(scene.Id));
        Assert.Equal("Brouhaha", channel.Track.Title);
        Assert.Equal(0.4, channel.Volume);
        Assert.Equal(2, channel.Position);
        Assert.True(channel.AutoPlay);
        Assert.False(channel.IsLooping);
        Assert.True(channel.FadeIn);
        Assert.True(channel.FadeOut);
        Assert.True(channel.IsOneShot);
    }

    private static MemoryStream ArchiveWithFreeScenesAAndB() => SignedArchive(new ExportManifest
    {
        ExportLevel = 4,
        FreeScenes = { new FreeSceneExport { Title = "A", Icon = "tavern" }, new FreeSceneExport { Title = "B", Icon = "swords" } }
    });

    private static async Task<IEnumerable<string>> FreeSceneTitlesAsync(ImportExportTestContext ctx) =>
        (await ctx.Scenes.GetScenesAsync(SceneDataService.OrphanSceneSessionId)).Select(s => s.Title);

    [Fact]
    public async Task Import_FreeScenes_AreAddedAfterTheExistingOnes_InPackOrder()
    {
        await using var dest = await ImportExportTestContext.CreateAsync();
        var x = await dest.Scenes.CreateFreeSceneAsync("X", "campfire", isFavorite: false);
        var y = await dest.Scenes.CreateFreeSceneAsync("Y", "campfire", isFavorite: false);
        await dest.Scenes.CreateFreeSceneAsync("Z", "campfire", isFavorite: false);
        await dest.Scenes.DeleteSceneAsync(x);
        await dest.Scenes.DeleteSceneAsync(y);

        using var archive = ArchiveWithFreeScenesAAndB();
        await dest.Service.ImportAsync(archive);

        Assert.Equal(new[] { "Z", "A", "B" }, await FreeSceneTitlesAsync(dest));
    }

    [Fact]
    public async Task Import_FreeSceneTwice_CreatesACopy()
    {
        await using var dest = await ImportExportTestContext.CreateAsync();
        using var archive = ArchiveWithFreeScenesAAndB();

        await dest.Service.ImportAsync(archive);
        archive.Position = 0;
        await dest.Service.ImportAsync(archive);

        Assert.Equal(new[] { "A", "B", "A", "B" }, await FreeSceneTitlesAsync(dest));
    }

    [Fact]
    public async Task Import_CancelledWhileCreatingFreeScenes_KeepsTheFirstOne()
    {
        await using var dest = await ImportExportTestContext.CreateAsync();
        using var cancellation = new CancellationTokenSource();
        var service = new ImportExportService(new CancellingSceneDataService(dest.Scenes, cancellation), dest.Library, dest.Store);
        using var archive = ArchiveWithFreeScenesAAndB();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ImportAsync(archive, cancellationToken: cancellation.Token));

        Assert.Equal(new[] { "A" }, await FreeSceneTitlesAsync(dest));
    }

    [Fact]
    public async Task Import_FreeSceneWithARejectedTrack_KeepsTheSceneWithoutTheChannel()
    {
        var hash = new string('b', 64);
        using var archive = SignedArchive(new ExportManifest
        {
            ExportLevel = 4,
            Tracks = { new TrackExport { Id = 1, Title = "Absente", Hash = hash, FileEntry = $"tracks/{hash}.wav" } },
            FreeScenes = { new FreeSceneExport { Title = "Taverne", Icon = "tavern", SceneTracks = { new SceneTrackExport { TrackId = 1 } } } }
        });

        await using var dest = await ImportExportTestContext.CreateAsync();
        var result = await dest.Service.ImportAsync(archive);

        Assert.Equal(1, result.TracksRejectedMissingEntry);
        Assert.Equal(new[] { "Taverne" }, await FreeSceneTitlesAsync(dest));
        // Omis en base, pas seulement ignoré au chargement de la scène.
        Assert.Equal(0, await dest.Db.Connection.Table<Resonance.Data.Entities.SceneTrackEntity>().CountAsync());
    }

    [Fact]
    public async Task Import_PackFromBeforeFreeScenes_StillWorks()
    {
        // Manifeste au format des anciens exports : pas de propriété "FreeScenes".
        var manifestBytes = Encoding.UTF8.GetBytes("""
            {"FormatVersion":1,"ExportLevel":4,"Campaigns":[{"Title":"C","Sessions":[]}],"Tracks":[],"Library":{"Categories":[]}}
            """);
        using var zipStream = new MemoryStream();
        using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
            WriteSignedManifest(zip, manifestBytes);

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream);

        Assert.Equal((1, 0), (result.CampaignsImported, result.FreeScenesImported));
        Assert.Empty(await FreeSceneTitlesAsync(dest));
    }

    [Fact]
    public async Task FullBackup_LeavesOutTheUntouchedDefaultScene()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        Assert.Single(await source.Scenes.GetFreeScenesAsync());

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.FullBackup }, zipStream);

        Assert.Empty((await ReadManifestAsync(zipStream)).FreeScenes);
    }

    [Theory]
    [InlineData(ExportLevel.StructureOnly, new[] { "C" }, new string[0], new string[0])]
    [InlineData(ExportLevel.StructureWithChannels, new[] { "C" }, new[] { "Pluie" }, new[] { "Pluie" })]
    [InlineData(ExportLevel.AudioLibraryOnly, new string[0], new string[0], new[] { "Pluie", "Brouhaha", "Inutilisée" })]
    public async Task OtherLevels_ContainOnlyTheirOwnContent(ExportLevel level, string[] campaigns, string[] channels, string[] tracks)
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var campaign = new Campaign { Title = "C" };
        await source.Scenes.SaveCampaignAsync(campaign);
        await source.Scenes.SaveCampaignAsync(new Campaign { Title = "Autre campagne" });
        var session = new Session { CampaignId = campaign.Id, Title = "Chapitre 1" };
        await source.Scenes.SaveSessionAsync(session);
        var scene = new Scene { SessionId = session.Id, Title = "Forêt" };
        await source.Scenes.SaveSceneAsync(scene);
        var campaignTrack = await AddTrackAsync(source, "Pluie");
        await source.Scenes.SaveSceneTrackAsync(new SceneTrack { SceneId = scene.Id, Track = campaignTrack });
        var freeSceneTrack = await AddTrackAsync(source, "Brouhaha");
        var freeScene = await source.Scenes.CreateFreeSceneAsync("Taverne", "tavern", isFavorite: false);
        await source.Scenes.SaveSceneTrackAsync(new SceneTrack { SceneId = freeScene.Id, Track = freeSceneTrack });
        var unusedTrack = await AddTrackAsync(source, "Inutilisée");
        var titlesById = new[] { campaignTrack, freeSceneTrack, unusedTrack }.ToDictionary(t => t.Id, t => t.Title);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = level, CampaignId = campaign.Id }, zipStream);

        var manifest = await ReadManifestAsync(zipStream);
        Assert.Empty(manifest.FreeScenes);
        Assert.Equal(campaigns, manifest.Campaigns.Select(c => c.Title));
        Assert.Equal(channels, manifest.Campaigns.SelectMany(c => c.Sessions).SelectMany(s => s.Scenes)
            .SelectMany(s => s.SceneTracks).Select(t => titlesById[t.TrackId]));
        Assert.Equal(tracks, manifest.Tracks.Select(t => t.Title));
        using var zip = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);
        Assert.Equal(tracks.Length, zip.Entries.Count(e => e.FullName.StartsWith("tracks/")));
    }

    /// <summary>Une campagne, les scènes libres « A » et « B » avec chacune sa piste, et une piste inutilisée. Rend l'id de « B ».</summary>
    private async Task<int> AddCampaignAndFreeScenesAAndBAsync(ImportExportTestContext ctx)
    {
        await ctx.Scenes.SaveCampaignAsync(new Campaign { Title = "C" });
        await AddTrackAsync(ctx, "Inutilisée");
        var a = await ctx.Scenes.CreateFreeSceneAsync("A", "tavern", isFavorite: false);
        await ctx.Scenes.SaveSceneTrackAsync(new SceneTrack { SceneId = a.Id, Track = await AddTrackAsync(ctx, "Piste de A") });
        var b = await ctx.Scenes.CreateFreeSceneAsync("B", "swords", isFavorite: false);
        await ctx.Scenes.SaveSceneTrackAsync(new SceneTrack { SceneId = b.Id, Track = await AddTrackAsync(ctx, "Piste de B"), Volume = 0.4 });
        return b.Id;
    }

    [Fact]
    public async Task ExportImport_AllFreeScenes_LeavesOutCampaignsAndUnusedTracks()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        await AddCampaignAndFreeScenesAAndBAsync(source);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.FreeScenes }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream);

        Assert.Equal((2, 0, 2), (result.FreeScenesImported, result.CampaignsImported, result.TracksCopied));
        Assert.Equal(new[] { "A", "B" }, await FreeSceneTitlesAsync(dest));
        foreach (var scene in await dest.Scenes.GetScenesAsync(SceneDataService.OrphanSceneSessionId))
            Assert.Equal($"Piste de {scene.Title}", Assert.Single(await dest.Scenes.GetSceneTracksAsync(scene.Id)).Track.Title);
    }

    [Fact]
    public async Task Export_OneFreeScene_ContainsOnlyItAndItsTracks()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var sceneB = await AddCampaignAndFreeScenesAAndBAsync(source);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.FreeScenes, FreeSceneId = sceneB }, zipStream);

        var manifest = await ReadManifestAsync(zipStream);
        var scene = Assert.Single(manifest.FreeScenes);
        Assert.Equal("B", scene.Title);
        var track = Assert.Single(manifest.Tracks);
        Assert.Equal("Piste de B", track.Title);
        var channel = Assert.Single(scene.SceneTracks);
        Assert.Equal((track.Id, 0.4), (channel.TrackId, channel.Volume));
        Assert.Empty(manifest.Campaigns);
        Assert.Null(manifest.Library);
    }

    [Fact]
    public async Task Export_FreeScenes_WithNothingToExport_Throws()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        Assert.Single(await source.Scenes.GetFreeScenesAsync());
        using var zipStream = new MemoryStream();

        await Assert.ThrowsAsync<InvalidOperationException>(() => source.Service.ExportAsync(
            new ExportRequest { Level = ExportLevel.FreeScenes }, zipStream));

        await source.Scenes.CreateFreeSceneAsync("A", "tavern", isFavorite: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => source.Service.ExportAsync(
            new ExportRequest { Level = ExportLevel.FreeScenes, FreeSceneId = 999 }, zipStream));

        Assert.Equal(0, zipStream.Length);
    }

    [Fact]
    public async Task Import_PackFromBeforeSpellsWereRemoved_IgnoresSpellsAndTheirCategories()
    {
        // Manifeste au format des anciens exports : liste "Spells" et catégories de type "Spell".
        var manifestBytes = Encoding.UTF8.GetBytes("""
            {"FormatVersion":1,"ExportLevel":4,"Campaigns":[{"Title":"C","Sessions":[]}],"Tracks":[],
             "Library":{"Spells":[{"Id":1,"Title":"Boule de feu","Description":"8d6"}],
                        "Categories":[{"Name":"Ambiance","LibraryType":"Track"},{"Name":"Évocation","LibraryType":"Spell"}]}}
            """);
        using var zipStream = new MemoryStream();
        using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
            WriteSignedManifest(zip, manifestBytes);

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream);

        Assert.Equal(1, result.CampaignsImported);
        Assert.Equal(new[] { "Ambiance" }, await dest.Library.GetCategoryNamesAsync(typeof(Track)));
    }

    [Fact]
    public async Task Export_SkipsTracksWhoseFileIsGone_AndImportDropsTheirChannels()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var kept = await AddTrackAsync(source, "Présente");
        var gone = await AddTrackAsync(source, "Disparue");
        File.Delete(gone.FilePath);
        var noFile = new Track { Title = "Sans fichier", FilePath = "" };
        await source.Library.SaveLibraryItemAsync(noFile);
        var campaign = new Campaign { Title = "C" };
        await source.Scenes.SaveCampaignAsync(campaign);
        var session = new Session { CampaignId = campaign.Id, Title = "S" };
        await source.Scenes.SaveSessionAsync(session);
        var scene = new Scene { SessionId = session.Id, Title = "Sc" };
        await source.Scenes.SaveSceneAsync(scene);
        foreach (var t in new[] { kept, gone, noFile })
            await source.Scenes.SaveSceneTrackAsync(new SceneTrack { SceneId = scene.Id, Track = t });

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.StructureWithChannels, CampaignId = campaign.Id }, zipStream);

        Assert.Equal(new[] { "Présente" }, (await ReadManifestAsync(zipStream)).Tracks.Select(t => t.Title));

        await using var dest = await ImportExportTestContext.CreateAsync();
        zipStream.Position = 0;
        await dest.Service.ImportAsync(zipStream);
        var importedSession = (await dest.Scenes.GetSessionsAsync((await dest.Scenes.GetCampaignsAsync()).Single().Id)).Single();
        var importedScene = (await dest.Scenes.GetScenesAsync(importedSession.Id)).Single();
        Assert.Equal("Présente", (await dest.Scenes.GetSceneTracksAsync(importedScene.Id)).Single().Track.Title);
        // Omis en base, pas seulement ignoré au chargement de la scène.
        Assert.Equal(1, await dest.Db.Connection.Table<Resonance.Data.Entities.SceneTrackEntity>().CountAsync());
    }

    [Fact]
    public async Task Export_ComputesTheHashOfTracksSavedWithoutOne()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        var track = await AddTrackAsync(source, "Ancienne", withHash: false);

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.AudioLibraryOnly }, zipStream);

        var exported = (await ReadManifestAsync(zipStream)).Tracks.Single();
        Assert.Equal(TrackTagHelper.ComputeSha256(track.FilePath), exported.Hash, ignoreCase: true);
        Assert.Equal($"tracks/{exported.Hash}.wav", exported.FileEntry);
    }

    [Fact]
    public async Task Export_ReportsProgressPerTrack()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        await AddTrackAsync(source, "A");
        await AddTrackAsync(source, "B");
        var progress = new RecordingProgress<ExportProgress>();

        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.AudioLibraryOnly }, zipStream, progress);

        Assert.Equal(new[] { ("A", 1, 2), ("B", 2, 2) }, progress.Reports.Select(p => (p.CurrentItem, p.Processed, p.Total)));
    }

    [Fact]
    public async Task Import_ReportsExtractionThenVerificationProgress_AndMeasuresDurations()
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        await AddTrackAsync(source, "A");
        await AddTrackAsync(source, "B");
        using var zipStream = new MemoryStream();
        await source.Service.ExportAsync(new ExportRequest { Level = ExportLevel.AudioLibraryOnly }, zipStream);

        await using var dest = await ImportExportTestContext.CreateAsync();
        var progress = new RecordingProgress<ImportProgress>();
        zipStream.Position = 0;
        var result = await dest.Service.ImportAsync(zipStream, progress);

        var extraction = progress.Reports.Where(p => !p.IsVerifyingTracks).ToList();
        Assert.Equal(new[] { ("A", 1, 2), ("B", 2, 2) }, extraction.Select(p => (p.CurrentItem, p.Processed, p.Total)));
        var verification = progress.Reports.Where(p => p.IsVerifyingTracks).ToList();
        Assert.Equal(new[] { 1, 2 }, verification.Select(p => p.Processed).Order());
        Assert.All(verification, p => Assert.Equal(2, p.Total));
        Assert.True(result.ExtractionDuration > TimeSpan.Zero);
        Assert.True(result.DatabaseSaveDuration > TimeSpan.Zero);
    }

    [Fact]
    public async Task Import_CountsAHashMismatchAsSuch()
    {
        var real = Encoding.UTF8.GetBytes("contenu réel");
        var declaredHash = new string('a', 64);
        using var archive = SignedArchive(
            new ExportManifest { ExportLevel = 3, Tracks = { new TrackExport { Id = 1, Title = "X", Hash = declaredHash, FileEntry = $"tracks/{declaredHash}.wav" } } },
            ($"tracks/{declaredHash}.wav", real));

        await using var dest = await ImportExportTestContext.CreateAsync();
        var result = await dest.Service.ImportAsync(archive);

        Assert.Equal((1, 1, 0), (result.TracksRejected, result.TracksRejectedHashMismatch, result.TracksCopied));
        Assert.All(dest.Store.CopiedFiles, f => Assert.False(File.Exists(f)));
    }

    [Fact]
    public async Task Import_CountsAMissingAudioEntry_AndKeepsTheRest()
    {
        var hash = new string('b', 64);
        using var archive = SignedArchive(new ExportManifest
        {
            ExportLevel = 4,
            Tracks = { new TrackExport { Id = 1, Title = "Absente", Hash = hash, FileEntry = $"tracks/{hash}.wav" } },
            Campaigns = { new CampaignExport { Title = "C" } }
        });

        await using var dest = await ImportExportTestContext.CreateAsync();
        var result = await dest.Service.ImportAsync(archive);

        Assert.Equal((1, 1, 1), (result.TracksRejected, result.TracksRejectedMissingEntry, result.CampaignsImported));
    }

    [Fact]
    public async Task Import_RejectsAFileThatIsNotAudio_AndDeletesIt()
    {
        var content = Encoding.UTF8.GetBytes("ceci n'est pas un fichier audio, mais le hash est bon");
        var hash = Sha256Hex(content);
        using var archive = SignedArchive(
            new ExportManifest { ExportLevel = 3, Tracks = { new TrackExport { Id = 1, Title = "Faux", Hash = hash, FileEntry = $"tracks/{hash}.wav" } } },
            ($"tracks/{hash}.wav", content));

        await using var dest = await ImportExportTestContext.CreateAsync();
        var result = await dest.Service.ImportAsync(archive);

        Assert.Equal((1, 1, 0), (result.TracksRejected, result.TracksRejectedNotDecodable, result.TracksCopied));
        Assert.Empty(await dest.Library.GetAllItemsTypeAsync(typeof(Track)));
        Assert.False(File.Exists(dest.Store.CopiedFiles.Single()));
    }

    [Fact]
    public async Task Import_RejectsAnUnexpectedEntry_EvenInAValidlySignedArchive()
    {
        using var archive = SignedArchive(new ExportManifest { ExportLevel = 1 }, ("notes.txt", Encoding.UTF8.GetBytes("?")));

        await using var dest = await ImportExportTestContext.CreateAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => dest.Service.ImportAsync(archive));
    }

    public static TheoryData<string> InvalidManifests => new() { "level0", "level6", "shortHash", "entryOtherHash", "entryBadName" };

    [Theory]
    [MemberData(nameof(InvalidManifests))]
    public async Task Import_RejectsAnInconsistentManifest(string kind)
    {
        var hash = new string('c', 64);
        var other = new string('d', 64);
        var manifest = kind switch
        {
            "level0" => new ExportManifest { ExportLevel = 0 },
            "level6" => new ExportManifest { ExportLevel = 6 },
            "shortHash" => new ExportManifest { ExportLevel = 3, Tracks = { new TrackExport { Hash = "abc", FileEntry = $"tracks/{hash}.wav" } } },
            "entryOtherHash" => new ExportManifest { ExportLevel = 3, Tracks = { new TrackExport { Hash = hash, FileEntry = $"tracks/{other}.wav" } } },
            _ => new ExportManifest { ExportLevel = 3, Tracks = { new TrackExport { Hash = hash, FileEntry = $"audio/{hash}.wav" } } },
        };
        using var archive = SignedArchive(manifest);

        await using var dest = await ImportExportTestContext.CreateAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => dest.Service.ImportAsync(archive));
        Assert.Empty(await dest.Scenes.GetCampaignsAsync());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public async Task Import_AcceptsTheBoundaryExportLevels(int level)
    {
        using var archive = SignedArchive(new ExportManifest { ExportLevel = level, Campaigns = { new CampaignExport { Title = "C" } } });

        await using var dest = await ImportExportTestContext.CreateAsync();
        var result = await dest.Service.ImportAsync(archive);

        Assert.Equal(1, result.CampaignsImported);
    }

    [Theory]
    [InlineData(ExportLevel.StructureOnly)]
    [InlineData(ExportLevel.AudioLibraryOnly)]
    [InlineData(ExportLevel.FullBackup)]
    [InlineData(ExportLevel.FreeScenes)]
    public async Task Export_StopsWhenCancelled(ExportLevel level)
    {
        await using var source = await ImportExportTestContext.CreateAsync();
        await AddTrackAsync(source, "A");
        var campaign = new Campaign { Title = "C" };
        await source.Scenes.SaveCampaignAsync(campaign);
        await source.Scenes.SaveSessionAsync(new Session { CampaignId = campaign.Id, Title = "S" });
        await source.Scenes.CreateFreeSceneAsync("A", "tavern", isFavorite: false);

        using var zipStream = new MemoryStream();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.Service.ExportAsync(
            new ExportRequest { Level = level, CampaignId = campaign.Id }, zipStream, cancellationToken: new CancellationToken(canceled: true)));
    }
}
