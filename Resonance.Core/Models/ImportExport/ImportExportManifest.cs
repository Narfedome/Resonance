namespace Resonance.Models.ImportExport
{
    /// <summary>
    /// Racine du fichier manifest.json d'un export .dmpack. Les Id repris ici sont ceux de la base
    /// source, valables uniquement à l'intérieur de ce fichier : ils servent à relier les entrées du
    /// manifeste entre elles (ex. SceneTrackExport.TrackId → TrackExport.Id), pas à identifier quoi
    /// que ce soit côté base de destination. L'import les remappe systématiquement vers de nouveaux
    /// Id locaux.
    /// </summary>
    public class ExportManifest
    {
        public int FormatVersion { get; set; } = 1;
        public int ExportLevel { get; set; }
        public DateTime ExportedAt { get; set; }
        public List<CampaignExport> Campaigns { get; set; } = new();

        /// <summary>
        /// Scènes libres, hors de toute campagne, dans leur ordre d'affichage. Absente des .dmpack
        /// d'avant leur export : la liste reste alors vide à la lecture.
        /// </summary>
        public List<FreeSceneExport> FreeScenes { get; set; } = new();

        public List<TrackExport> Tracks { get; set; } = new();
        public LibraryExport? Library { get; set; }
    }

    public class CampaignExport
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public List<SessionExport> Sessions { get; set; } = new();
    }

    public class SessionExport
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public List<SceneExport> Scenes { get; set; } = new();
    }

    public class SceneExport
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public List<SceneTrackExport> SceneTracks { get; set; } = new();
    }

    /// <summary>Scène libre : une scène avec, en plus, son icône et son état de favorite.</summary>
    public class FreeSceneExport : SceneExport
    {
        /// <summary>Nom de l'icône, tel qu'enregistré avec la scène.</summary>
        public string Icon { get; set; } = string.Empty;

        /// <summary>Vrai si la scène est épinglée dans le menu du feu de camp du mixeur.</summary>
        public bool IsFavorite { get; set; }
    }

    public class SceneTrackExport
    {
        public int TrackId { get; set; }
        public double Volume { get; set; }
        public int Position { get; set; }
        public bool AutoPlay { get; set; }
        public bool IsLooping { get; set; }
        public bool FadeIn { get; set; }
        public bool FadeOut { get; set; }
        public bool IsOneShot { get; set; }
    }

    /// <summary>
    /// Métadonnées d'une track référencée par l'export. <see cref="FileEntry"/> pointe vers l'entrée
    /// du zip ("tracks/&lt;hash&gt;.ext") ; le nom est toujours dérivé du hash, jamais du nom de
    /// fichier original, pour ne jamais faire confiance à un chemin arbitraire à l'extraction.
    /// </summary>
    public class TrackExport
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public double DurationSeconds { get; set; }
        public double DefaultVolume { get; set; }
        public string Hash { get; set; } = string.Empty;
        public string FileEntry { get; set; } = string.Empty;
    }

    /// <summary>
    /// Catégories de la bibliothèque. Les .dmpack d'avant le retrait des sorts ont aussi une liste
    /// "Spells" : propriété inconnue, ignorée à la lecture (comportement par défaut de System.Text.Json).
    /// </summary>
    public class LibraryExport
    {
        public List<CategoryExport> Categories { get; set; } = new();
    }

    public class CategoryExport
    {
        public string Name { get; set; } = string.Empty;
        public string LibraryType { get; set; } = string.Empty;
    }
}
