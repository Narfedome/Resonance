using CommunityToolkit.Mvvm.Input;
using Resonance.Components.Dialogs;
using Resonance.Models;

namespace Resonance.Features.AudioMixer.FreeScenes;

public enum FreeScenesAction { Launch, Create, Manage }

/// <summary>Ce que l'utilisateur a choisi dans « Mes scènes libres » (Scene nul pour Create).</summary>
public sealed record FreeScenesChoice(FreeScenesAction Action, Scene? Scene);

/// <summary>
/// Liste complète des scènes libres (maquette P10) : lancer, mettre ou retirer l'étoile favorite
/// (enregistré tout de suite, sans fermer), appui long ou clic droit pour modifier/supprimer, et
/// « Nouvelle scène libre ». Lancer, gérer et créer ferment la liste : c'est le mixeur qui enchaîne.
/// </summary>
public partial class FreeScenesViewModel : DialogViewModel<FreeScenesChoice?>
{
    private readonly Func<Scene, Task> _saveScene;

    public FreeScenesViewModel(IReadOnlyList<FreeSceneItem> items, Func<Scene, Task> saveScene)
    {
        Items = items;
        _saveScene = saveScene;
    }

    public IReadOnlyList<FreeSceneItem> Items { get; }

    protected override FreeScenesChoice? CancelResult => null;

    [RelayCommand]
    private void Launch(FreeSceneItem item) => Close(new FreeScenesChoice(FreeScenesAction.Launch, item.Scene));

    [RelayCommand]
    private void Manage(FreeSceneItem? item)
    {
        if (item != null)
            Close(new FreeScenesChoice(FreeScenesAction.Manage, item.Scene));
    }

    [RelayCommand]
    private void Create() => Close(new FreeScenesChoice(FreeScenesAction.Create, null));

    [RelayCommand]
    private async Task ToggleFavorite(FreeSceneItem item)
    {
        item.IsFavorite = !item.IsFavorite;
        await _saveScene(item.Scene);
    }
}
