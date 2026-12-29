using System.Globalization;

namespace Resonance.Features.Campaigns
{
    public enum CampaignLevel { Campaign, Chapter, Scene }

    /// <summary>
    /// Ligne de l'arbre des Campagnes : son niveau, son id et l'id de son parent (0 pour une
    /// campagne).
    /// </summary>
    public readonly record struct TreeItemKey(CampaignLevel Level, int Id, int ParentId);

    /// <summary>
    /// Règles du formulaire et de l'arbre des Campagnes : niveau proposé à la création, nom
    /// enregistré et acceptation d'un glisser-déposer.
    /// </summary>
    public static class CampaignRules
    {
        /// <summary>
        /// Niveau pré-rempli par le bouton « + » d'après la ligne sélectionnée : rien → campagne ;
        /// campagne → chapitre ; chapitre ou scène → scène.
        /// </summary>
        public static CampaignLevel DefaultCreateLevel(CampaignLevel? selected) => selected switch
        {
            null => CampaignLevel.Campaign,
            CampaignLevel.Campaign => CampaignLevel.Chapter,
            _ => CampaignLevel.Scene,
        };

        /// <summary>
        /// Nom tel qu'il est enregistré : sans espaces autour, première lettre en majuscule selon la
        /// culture courante.
        /// </summary>
        /// <returns>Le nom nettoyé, ou <c>null</c> quand il est vide et doit être refusé.</returns>
        public static string? CleanName(string? raw)
        {
            var name = raw?.Trim();
            if (string.IsNullOrEmpty(name)) return null;
            return char.ToUpper(name[0], CultureInfo.CurrentCulture) + name[1..];
        }

        /// <summary>
        /// Un glisser-déposer ne réordonne qu'entre deux lignes distinctes de même niveau et de même
        /// parent ; toute autre combinaison est ignorée.
        /// </summary>
        public static bool CanReorder(TreeItemKey dragged, TreeItemKey target) =>
            dragged.Level == target.Level && dragged.ParentId == target.ParentId && dragged.Id != target.Id;
    }
}
