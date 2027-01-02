namespace Resonance.Services.Broadcast
{
    /// <summary>
    /// Retire d'un texte les codes secrets connus, avant qu'il soit écrit quelque part. Un code remplacé
    /// reste protégé : une erreur tardive peut encore le citer. Appelable depuis plusieurs fils.
    /// </summary>
    public static class SecretRedactor
    {
        private static readonly object Lock = new();

        // Jamais modifié sur place : Redact le lit sans verrou. Du plus long au plus court, pour qu'un
        // code contenu dans un autre n'en laisse pas un morceau visible.
        private static volatile BotSecret[] _secrets = [];

        public static void Protect(BotSecret secret)
        {
            lock (Lock)
            {
                if (_secrets.Any(known => known.Reveal() == secret.Reveal()))
                    return;
                _secrets = [.. _secrets.Append(secret).OrderByDescending(known => known.Reveal().Length)];
            }
        }

        public static string Redact(string text)
        {
            foreach (var secret in _secrets)
                text = text.Replace(secret.Reveal(), secret.ToString(), StringComparison.Ordinal);
            return text;
        }
    }
}
