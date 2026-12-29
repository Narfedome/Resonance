using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Resonance.Features.AudioMixer.FreeScenes;
using Resonance.Models;
using Resonance.Resources.Icons;
using Resonance.Services;

namespace Resonance.Features.AudioMixer
{
    // Scènes libres (lot 2) : plusieurs scènes hors campagne, chacune avec une icône et une étoile
    // favorite. Le bouton feu de camp ouvre un menu (retour à la scène de campagne quittée, favorites,
    // nouvelle scène, toutes les scènes) ; une seule scène joue à la fois.
    public partial class AudioMixerViewModel
    {
        private const string LastFreeSceneKey = "Mixer.LastFreeSceneId";

        /// <summary>Scène libre affichée (nulle hors scène libre).</summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ActiveFreeSceneGlyph))]
        [NotifyPropertyChangedFor(nameof(ActiveFreeSceneTitle))]
        [NotifyPropertyChangedFor(nameof(ActiveFreeSceneIsFavorite))]
        [NotifyPropertyChangedFor(nameof(ShowFreeSceneKindLabel))]
        private Scene? activeFreeScene;

        public string ActiveFreeSceneGlyph => FreeSceneIcons.GlyphFor(ActiveFreeScene?.Icon);

        public string ActiveFreeSceneTitle =>
            ActiveFreeScene != null ? FreeSceneItem.DisplayTitleOf(ActiveFreeScene) : Loc["MixerFreeform"];

        public bool ActiveFreeSceneIsFavorite => ActiveFreeScene?.IsFavorite == true;

        /// <summary>Sous-titre « Scène libre » : inutile sous une scène qui porte déjà ce nom.</summary>
        public bool ShowFreeSceneKindLabel => ActiveFreeSceneTitle != Loc["MixerFreeform"];

        /// <summary>Scène libre ouverte par défaut : la dernière utilisée, sinon la première.</summary>
        private async Task<Scene> ResolveDefaultFreeSceneAsync()
        {
            var scenes = await _sceneDataService.GetFreeScenesAsync();
            var lastId = Preferences.Default.Get(LastFreeSceneKey, 0);
            return scenes.FirstOrDefault(s => s.Id == lastId) ?? scenes[0];
        }

        private static void RememberLastFreeScene(Scene scene) =>
            Preferences.Default.Set(LastFreeSceneKey, scene.Id);

        // ── Menu du feu de camp ───────────────────────────────────

        [RelayCommand]
        private async Task OpenFreeSceneMenu()
        {
            var scenes = await _sceneDataService.GetFreeScenesAsync();
            var entries = new List<FreeSceneMenuEntry>();

            if (CanReturnFromFreeform)
                entries.Add(new FreeSceneMenuEntry(FreeSceneMenuKind.Return, SolidFont.Reply, "FontSolid",
                    string.Format(Loc["MixerReturnToScene"], _returnScene!.Title)));

            foreach (var scene in scenes.Where(s => s.IsFavorite))
                entries.Add(new FreeSceneMenuEntry(FreeSceneMenuKind.Scene, FreeSceneIcons.GlyphFor(scene.Icon), "RpgAwesome",
                    FreeSceneItem.DisplayTitleOf(scene), IsActive: IsFreeformActive && scene.Id == _activeScene?.Id) { Scene = scene });

            entries.Add(new FreeSceneMenuEntry(FreeSceneMenuKind.Create, SolidFont.Plus, "FontSolid", Loc["FreeSceneNew"]));
            entries.Add(new FreeSceneMenuEntry(FreeSceneMenuKind.ShowAll, SolidFont.List, "FontSolid", Loc["FreeSceneAll"]));

            var rank = await ShowDialogAsync(new FreeSceneMenuDialog(new FreeSceneMenuViewModel(entries)));
            var index = rank - 1; // 0 = fermé, cf. FreeSceneMenuViewModel
            if (index < 0 || index >= entries.Count) return;

            var choice = entries[index];
            switch (choice.Kind)
            {
                case FreeSceneMenuKind.Return:
                    await ReturnFromFreeform();
                    break;
                case FreeSceneMenuKind.Scene when choice.Scene != null:
                    await OpenFreeSceneAsync(choice.Scene);
                    break;
                case FreeSceneMenuKind.Create:
                    await CreateFreeScene();
                    break;
                case FreeSceneMenuKind.ShowAll:
                    await ShowAllFreeScenes();
                    break;
            }
        }

        // ── Création / modification ───────────────────────────────

        [RelayCommand]
        private async Task CreateFreeScene()
        {
            var dialog = new FreeSceneEditViewModel(Loc["FreeSceneNew"], Loc["FreeSceneCreateButton"], showCreateHint: true);
            if (await ShowDialogAsync(new FreeSceneEditDialog(dialog)) != true) return;

            var scene = await _sceneDataService.CreateFreeSceneAsync(dialog.Name, dialog.SelectedIconKey, dialog.IsFavorite);
            await OpenFreeSceneAsync(scene);
        }

        private async Task<bool> EditFreeSceneAsync(Scene scene)
        {
            var displayedTitle = FreeSceneItem.DisplayTitleOf(scene);
            var dialog = new FreeSceneEditViewModel(Loc["FreeSceneEditTitle"], Loc["BtnSave"], showCreateHint: false,
                displayedTitle, scene.Icon, scene.IsFavorite);
            if (await ShowDialogAsync(new FreeSceneEditDialog(dialog)) != true) return false;

            scene.Title = SceneDataService.FreeSceneTitleToSave(scene.Title, displayedTitle, dialog.Name);
            scene.Icon = dialog.SelectedIconKey;
            scene.IsFavorite = dialog.IsFavorite;
            await _sceneDataService.SaveSceneAsync(scene);
            RefreshActiveFreeScene(scene);
            return true;
        }

        /// <summary>L'en-tête de la scène libre suit une modification faite ailleurs (liste, étoile).</summary>
        private void RefreshActiveFreeScene(Scene changed)
        {
            if (ActiveFreeScene?.Id != changed.Id) return;
            ActiveFreeScene = changed;
            OnPropertyChanged(nameof(ActiveFreeSceneGlyph));
            OnPropertyChanged(nameof(ActiveFreeSceneTitle));
            OnPropertyChanged(nameof(ActiveFreeSceneIsFavorite));
            OnPropertyChanged(nameof(ShowFreeSceneKindLabel));
        }

        /// <summary>Étoile de l'en-tête : met ou retire la scène libre en cours des favorites.</summary>
        [RelayCommand]
        private async Task ToggleActiveFreeSceneFavorite()
        {
            if (ActiveFreeScene is not Scene scene) return;
            scene.IsFavorite = !scene.IsFavorite;
            await _sceneDataService.SaveSceneAsync(scene);
            RefreshActiveFreeScene(scene);
        }

        // ── Toutes mes scènes libres ──────────────────────────────

        [RelayCommand]
        private async Task ShowAllFreeScenes()
        {
            // La liste se rouvre après « modifier » / « supprimer », pour enchaîner sans la rechercher.
            while (true)
            {
                var items = new List<FreeSceneItem>();
                foreach (var scene in await _sceneDataService.GetFreeScenesAsync())
                {
                    var (loops, oneShots) = await _sceneDataService.GetSceneTrackKindCountsAsync(scene.Id);
                    items.Add(new FreeSceneItem(scene, IsFreeformActive && scene.Id == _activeScene?.Id,
                        FreeSceneItem.SummaryOf(loops, oneShots)));
                }

                var vm = new FreeScenesViewModel(items, async scene =>
                {
                    await _sceneDataService.SaveSceneAsync(scene);
                    RefreshActiveFreeScene(scene);
                });
                var choice = await ShowDialogAsync(new FreeScenesDialog(vm));
                if (choice == null) return;

                switch (choice.Action)
                {
                    case FreeScenesAction.Launch when choice.Scene != null:
                        await OpenFreeSceneAsync(choice.Scene);
                        return;
                    case FreeScenesAction.Create:
                        await CreateFreeScene();
                        return;
                    case FreeScenesAction.Manage when choice.Scene != null:
                        await ManageFreeSceneAsync(choice.Scene);
                        break; // retour à la liste
                    default:
                        return;
                }
            }
        }

        /// <summary>Appui long sur une scène de la liste : modifier ou supprimer.</summary>
        private async Task ManageFreeSceneAsync(Scene scene)
        {
            var title = FreeSceneItem.DisplayTitleOf(scene);
            var index = await ShowActionSheetIndexAsync(title, Loc["FreeSceneEdit"], Loc["BtnDelete"]);
            if (index == 0)
                await EditFreeSceneAsync(scene);
            else if (index == 1)
                await DeleteFreeSceneAsync(scene, title);
        }

        private async Task DeleteFreeSceneAsync(Scene scene, string title)
        {
            if (!await ConfirmDeleteAsync(title)) return;

            // La scène en cours de lecture ne disparaît pas sous les pieds du mixeur : on bascule
            // d'abord sur une autre scène libre (créée au besoin s'il n'en reste aucune).
            var wasActive = IsFreeformActive && _activeScene?.Id == scene.Id;
            await _sceneDataService.DeleteSceneAsync(scene);

            if (wasActive)
            {
                var remaining = await _sceneDataService.GetFreeScenesAsync();
                await SwitchFreeSceneAfterDeleteAsync(remaining[0]);
            }
        }

        // OpenFreeSceneAsync ignore une demande quand une scène libre est déjà active et que la cible
        // est la scène courante : ici la scène courante vient d'être supprimée, on force la bascule.
        private async Task SwitchFreeSceneAfterDeleteAsync(Scene next)
        {
            _activeScene = null;
            await OpenFreeSceneAsync(next);
        }
    }
}
