using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace Resonance.Models
{
    public partial class Scene : ObservableObject
    {
        public int Id { get; set; }

        public int SessionId { get; set; }

        public int Position { get; set; }

        [ObservableProperty]
        private string title = string.Empty;

        [ObservableProperty]
        private ObservableCollection<SceneTrack> tracks = new();

        // Scènes libres seulement (cf. SceneEntity.Icon / IsFavorite).
        [ObservableProperty]
        private string icon = string.Empty;

        [ObservableProperty]
        private bool isFavorite;

        /// <summary>Scène libre : hors de toute campagne (cf. SceneDataService.OrphanSceneSessionId).</summary>
        public bool IsFree => SessionId == 0;
    }
}
