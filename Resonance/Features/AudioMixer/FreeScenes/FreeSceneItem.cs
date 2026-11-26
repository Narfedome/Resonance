using CommunityToolkit.Mvvm.ComponentModel;
using Resonance.Models;
using Resonance.Services;

namespace Resonance.Features.AudioMixer.FreeScenes;

/// <summary>Une scène libre telle qu'affichée dans le menu du feu de camp et dans « Mes scènes libres ».</summary>
public partial class FreeSceneItem : ObservableObject
{
    public FreeSceneItem(Scene scene, bool isActive, string summary = "")
    {
        Scene = scene;
        IsActive = isActive;
        Summary = summary;
    }

    public Scene Scene { get; }

    public bool IsActive { get; }

    public string Summary { get; }

    public string Glyph => FreeSceneIcons.GlyphFor(Scene.Icon);

    public string DisplayTitle => DisplayTitleOf(Scene);

    public bool IsFavorite
    {
        get => Scene.IsFavorite;
        set
        {
            if (Scene.IsFavorite == value) return;
            Scene.IsFavorite = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Nom affiché : la toute première scène libre (titre technique « Freeform », cf.
    /// SceneDataService.FreeformDefaultTitle) s'affiche « Scène libre » dans la langue courante.
    /// </summary>
    public static string DisplayTitleOf(Scene scene) =>
        scene.Title == SceneDataService.FreeformDefaultTitle || string.IsNullOrWhiteSpace(scene.Title)
            ? LocalizationService.Instance["MixerFreeform"]
            : scene.Title;

    /// <summary>« 2 ambiances · 1 effet », ou « Vide ».</summary>
    public static string SummaryOf(int loops, int oneShots)
    {
        var loc = LocalizationService.Instance;
        var parts = new List<string>();
        if (loops > 0) parts.Add(string.Format(loc["FreeSceneSummaryLoops"], loops));
        if (oneShots > 0) parts.Add(string.Format(loc["FreeSceneSummaryOneShots"], oneShots));
        return parts.Count > 0 ? string.Join(" · ", parts) : loc["FreeSceneSummaryEmpty"];
    }
}
