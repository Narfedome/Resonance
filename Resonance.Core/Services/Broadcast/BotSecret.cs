namespace Resonance.Services.Broadcast
{
    /// <summary>Code secret du bot Discord. Sa valeur ne sort que par <see cref="Reveal"/>.</summary>
    public sealed class BotSecret
    {
        private readonly string _value;

        private BotSecret(string value) => _value = value;

        /// <summary>Code collé par l'utilisateur, sans les blancs qui l'entourent ; null s'il ne reste rien.</summary>
        public static BotSecret? Parse(string? text) =>
            string.IsNullOrWhiteSpace(text) ? null : new BotSecret(text.Trim());

        public string Reveal() => _value;

        /// <summary>Masque, pour qu'un texte ou un journal qui cite l'objet ne montre pas le code.</summary>
        public override string ToString() => "***";
    }
}
