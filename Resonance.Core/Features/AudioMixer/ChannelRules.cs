namespace Resonance.Features.AudioMixer
{
    /// <summary>
    /// Règles du rangement des canaux du mixeur.
    /// </summary>
    public static class ChannelRules
    {
        /// <summary>
        /// Le glisser-déposer range les canaux à l'intérieur d'une famille (ambiances ou effets),
        /// jamais d'une famille à l'autre.
        /// </summary>
        public static bool CanReorder(bool draggedIsOneShot, bool targetIsOneShot) =>
            draggedIsOneShot == targetIsOneShot;

        private const double MinEffectPadWidth = 120;
        private const int MaxEffectPadColumns = 3;

        /// <summary>
        /// Nombre de pads d'effets par ligne sur ordinateur : autant que la largeur en accepte sans
        /// couper leur nom, entre 1 et 3.
        /// </summary>
        public static int EffectPadColumns(double availableWidth) =>
            Math.Clamp((int)(availableWidth / MinEffectPadWidth), 1, MaxEffectPadColumns);
    }
}
