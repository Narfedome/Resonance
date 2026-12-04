namespace Resonance.Features.AudioMixer
{
    public enum SceneMove { Previous, Next }

    /// <summary>
    /// Nombre de scènes des chapitres voisins du chapitre courant ; <c>null</c> quand il n'y a pas
    /// de chapitre de ce côté.
    /// </summary>
    public readonly record struct ChapterNeighbors(int? PreviousSceneCount, int? NextSceneCount);

    /// <summary>
    /// Scène visée par Précédent/Suivant : <see cref="ChapterOffset"/> vaut -1, 0 ou 1 (chapitre
    /// précédent, courant ou suivant) et <see cref="SceneIndex"/> est l'index 0 dans ce chapitre.
    /// </summary>
    public readonly record struct SceneTarget(int ChapterOffset, int SceneIndex);

    /// <summary>
    /// Décide où mènent les flèches Précédent/Suivant du mixeur : la scène voisine dans le
    /// chapitre ; en bout de chapitre, le chapitre voisin seulement s'il existe et a des scènes
    /// (première scène pour Suivant, dernière pour Précédent), jamais plus loin.
    /// </summary>
    public static class SceneNavigator
    {
        /// <param name="sceneIndex">Index 0 de la scène courante dans son chapitre, ou -1 quand aucune
        /// scène n'est sélectionnée.</param>
        /// <returns>La scène visée, ou <c>null</c> quand la flèche ne mène nulle part.</returns>
        public static SceneTarget? Target(int sceneIndex, int sceneCount, ChapterNeighbors neighbors, SceneMove move)
        {
            if (move == SceneMove.Next)
            {
                if (sceneIndex + 1 < sceneCount) return new SceneTarget(0, sceneIndex + 1);
                return neighbors.NextSceneCount > 0 ? new SceneTarget(1, 0) : null;
            }

            if (sceneIndex > 0) return new SceneTarget(0, sceneIndex - 1);
            return neighbors.PreviousSceneCount is int previousCount && previousCount > 0
                ? new SceneTarget(-1, previousCount - 1)
                : null;
        }
    }
}
