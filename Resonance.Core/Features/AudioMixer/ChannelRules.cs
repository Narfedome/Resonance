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
    }
}
