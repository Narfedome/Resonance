using CommunityToolkit.Maui.Views;
using Resonance.Components.Dialogs;

namespace Resonance.Features.AudioMixer.FreeScenes;

/// <summary>Pur wrapper XAML lié à FreeScenesViewModel.</summary>
public partial class FreeScenesDialog : Popup<FreeScenesChoice>
{
    public FreeScenesDialog(FreeScenesViewModel viewModel)
    {
        InitializeComponent();
        ListScroll.MaximumHeightRequest = DialogSizing.MaxContentHeight();
        BindingContext = viewModel;
        viewModel.CloseRequested += async choice => await CloseAsync(choice!);
    }
}
