using CommunityToolkit.Maui.Views;

namespace Resonance.Features.AudioMixer.FreeScenes;

/// <summary>Pur wrapper XAML lié à FreeSceneMenuViewModel.</summary>
public partial class FreeSceneMenuDialog : Popup<int>
{
    public FreeSceneMenuDialog(FreeSceneMenuViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        viewModel.CloseRequested += async index => await CloseAsync(index);
    }
}
