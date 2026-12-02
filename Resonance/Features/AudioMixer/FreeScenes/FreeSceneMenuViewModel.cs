using CommunityToolkit.Mvvm.Input;
using Resonance.Components.Dialogs;

namespace Resonance.Features.AudioMixer.FreeScenes;

public enum FreeSceneMenuKind { Return, Scene, Create, ShowAll }

/// <summary>Une ligne du menu du feu de camp.</summary>
public sealed record FreeSceneMenuEntry(FreeSceneMenuKind Kind, string Glyph, string IconFont, string Label, bool IsActive = false)
{
    /// <summary>Scène visée (Kind = Scene).</summary>
    public Models.Scene? Scene { get; init; }
}

/// <summary>
/// Menu du bouton feu de camp (maquettes P04/P09) : retour à la scène de campagne quittée, scènes
/// libres favorites, « Nouvelle scène libre » et « Toutes mes scènes libres ». Retourne le RANG de
/// la ligne choisie, à partir de 1 : 0 veut dire fermé (un tap à côté d'un popup renvoie toujours 0,
/// qu'il ne faut pas confondre avec la première ligne).
/// </summary>
public partial class FreeSceneMenuViewModel : DialogViewModel<int>
{
    public FreeSceneMenuViewModel(IReadOnlyList<FreeSceneMenuEntry> entries) => Entries = entries;

    public IReadOnlyList<FreeSceneMenuEntry> Entries { get; }

    protected override int CancelResult => 0;

    [RelayCommand]
    private void Select(FreeSceneMenuEntry entry)
    {
        Close(Entries.ToList().IndexOf(entry) + 1);
    }
}
