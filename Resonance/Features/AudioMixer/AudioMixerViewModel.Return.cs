using CommunityToolkit.Mvvm.Input;
using Resonance.Models;

namespace Resonance.Features.AudioMixer
{
    // Retour de la scène libre vers la scène de campagne qu'on a quittée pour y aller : proposé en
    // tête du menu du feu de camp et par la pastille « ↩ » de l'en-tête de la scène libre, au lieu de
    // laisser chercher soi-même chapitre et scène dans le sélecteur.
    public partial class AudioMixerViewModel
    {
        private Session? _returnSession;
        private Scene? _returnScene;

        /// <summary>En scène libre, avec une scène de campagne où revenir.</summary>
        public bool CanReturnFromFreeform => IsFreeformActive && _returnScene != null && _returnSession != null;

        /// <summary>Libellé du retour : « Revenir à « Salle commune » ».</summary>
        public string ReturnFromFreeformLabel =>
            CanReturnFromFreeform ? string.Format(Loc["MixerReturnToScene"], _returnScene!.Title) : string.Empty;

        /// <summary>Nom seul de la scène de campagne où revenir (pastille de l'en-tête).</summary>
        public string ReturnSceneTitle => _returnScene?.Title ?? string.Empty;

        partial void OnIsFreeformActiveChanged(bool value)
        {
            if (!value)
                ActiveFreeScene = null;
            NotifyReturnChanged();
            OnPropertyChanged(nameof(ShowFreeSceneEmpty));
        }

        private void RememberReturnScene(Session? session, Scene? scene)
        {
            _returnSession = session;
            _returnScene = scene;
            NotifyReturnChanged();
        }

        private void NotifyReturnChanged()
        {
            OnPropertyChanged(nameof(CanReturnFromFreeform));
            OnPropertyChanged(nameof(ReturnFromFreeformLabel));
            OnPropertyChanged(nameof(ReturnSceneTitle));
        }

        [RelayCommand]
        private async Task ReturnFromFreeform()
        {
            if (_returnSession is not Session session || _returnScene is not Scene scene)
                return;

            var campaign = (await _sceneDataService.GetCampaignsAsync()).FirstOrDefault(c => c.Id == session.CampaignId);
            if (campaign == null)
            {
                // La campagne a disparu entre-temps : plus rien où revenir.
                RememberReturnScene(null, null);
                return;
            }

            await LoadFromPlayAsync(campaign, session, scene);
        }
    }
}
