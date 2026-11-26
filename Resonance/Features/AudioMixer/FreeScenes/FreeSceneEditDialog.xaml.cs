using CommunityToolkit.Maui.Views;
using Resonance.Components.Dialogs;

namespace Resonance.Features.AudioMixer.FreeScenes;

/// <summary>Pur wrapper XAML lié à FreeSceneEditViewModel.</summary>
public partial class FreeSceneEditDialog : Popup<bool>
{
    public FreeSceneEditDialog(FreeSceneEditViewModel viewModel)
    {
        InitializeComponent();
        ContentScroll.MaximumHeightRequest = DialogSizing.MaxContentHeight() * 1.4;
        BindingContext = viewModel;
        viewModel.CloseRequested += async saved => await CloseAsync(saved);

        Opened += (_, _) =>
        {
            NameEntry.Focus();
            NameEntry.CursorPosition = NameEntry.Text?.Length ?? 0;
        };
    }
}
