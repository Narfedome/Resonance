using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Resonance.Components.Dialogs;

namespace Resonance.Features.AudioMixer.FreeScenes;

/// <summary>Une icône dans la grille de choix du dialogue.</summary>
public partial class FreeSceneIconOption : ObservableObject
{
    public FreeSceneIconOption(FreeSceneIcon icon) => Icon = icon;

    public FreeSceneIcon Icon { get; }

    public string Glyph => Icon.Glyph;

    [ObservableProperty]
    private bool isSelected;
}

/// <summary>
/// Création ou modification d'une scène libre (maquette P05) : nom, icône, étoile favorite. Ne
/// persiste rien : l'appelant lit Name/SelectedIconKey/IsFavorite une fois le dialogue confirmé.
/// </summary>
public partial class FreeSceneEditViewModel : DialogViewModel<bool>
{
    public FreeSceneEditViewModel(string title, string confirmText, bool showCreateHint,
        string name = "", string? iconKey = null, bool isFavorite = true)
    {
        Title = title;
        ConfirmText = confirmText;
        ShowCreateHint = showCreateHint;
        Name = name;
        IsFavorite = isFavorite;
        Icons = FreeSceneIcons.All.Select(i => new FreeSceneIconOption(i)).ToList();
        SelectIcon(Icons.FirstOrDefault(o => o.Icon.Key == iconKey) ?? Icons[0]);
    }

    protected override bool CancelResult => false;

    public string Title { get; }

    public string ConfirmText { get; }

    /// <summary>« Hors campagne : vous pourrez la rejouer… » : seulement à la création.</summary>
    public bool ShowCreateHint { get; }

    public IReadOnlyList<FreeSceneIconOption> Icons { get; }

    public string SelectedIconKey => Icons.First(o => o.IsSelected).Icon.Key;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string name = string.Empty;

    [ObservableProperty]
    private bool isFavorite;

    [RelayCommand]
    private void SelectIcon(FreeSceneIconOption option)
    {
        foreach (var o in Icons)
            o.IsSelected = o == option;
    }

    [RelayCommand]
    private void ToggleFavorite() => IsFavorite = !IsFavorite;

    private bool CanSave() => !string.IsNullOrWhiteSpace(Name);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        Name = Name.Trim();
        Close(true);
    }
}
