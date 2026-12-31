using System.Text.Json;

namespace Resonance.Tests;

/// <summary>La liste « mutate » de stryker-config.json est nominative : un fichier oublié n'est jamais muté, et la CI
/// reste verte sans rien mesurer. Chaque fichier de Resonance.Core est donc soit dans cette liste, soit exclu ici.</summary>
public class MutationCoverageTests
{
    /// <summary>Fichiers sans décision à éprouver : modèles et tables (des propriétés), et une interface.</summary>
    private static readonly string[] Excluded =
    [
        "Data/Entities/CampaignEntity.cs",
        "Data/Entities/CategoryEntity.cs",
        "Data/Entities/IPositioned.cs",
        "Data/Entities/LibraryItemEntity.cs",
        "Data/Entities/SceneEntity.cs",
        "Data/Entities/SceneTrackEntity.cs",
        "Data/Entities/SessionEntity.cs",
        "Data/Entities/TrackEntity.cs",
        "Models/Campaign.cs",
        "Models/Feedback/FeedbackReport.cs",
        "Models/ImportExport/ImportExportManifest.cs",
        "Models/ImportExport/ImportExportRequestTypes.cs",
        "Models/Library/LibraryItem.cs",
        "Models/Library/Track.cs",
        "Models/Scene.cs",
        "Models/SceneTrack.cs",
        "Models/Session.cs",
        "Services/ITrackFileStore.cs"
    ];

    [Fact]
    public void EveryCoreFile_IsMutatedOrExcluded()
    {
        var tests = TestProjectFolder();
        var core = Path.GetFullPath(Path.Combine(tests, "..", "Resonance.Core"));
        var files = Directory.EnumerateFiles(core, "*.cs", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(core, f).Replace('\\', '/'))
            .Where(f => !f.StartsWith("obj/") && !f.StartsWith("bin/"))
            .Order(StringComparer.Ordinal);

        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(tests, "stryker-config.json")));
        var mutated = config.RootElement.GetProperty("stryker-config").GetProperty("mutate").EnumerateArray()
            .Select(p => p.GetString()!.Replace("**/", ""));

        // L'égalité attrape aussi une ligne en trop : fichier supprimé, renommé ou cité dans les deux listes.
        Assert.Equal(mutated.Concat(Excluded).Order(StringComparer.Ordinal), files);
    }

    private static string TestProjectFolder()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
            if (File.Exists(Path.Combine(folder.FullName, "stryker-config.json"))) return folder.FullName;
        throw new DirectoryNotFoundException("stryker-config.json introuvable au-dessus des tests");
    }
}
