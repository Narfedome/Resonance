using Resonance.Resources.Icons;

namespace Resonance.Features.AudioMixer.FreeScenes;

/// <summary>Une icône proposée pour une scène libre : clé stockée en base, glyphe RPG Awesome affiché.</summary>
public sealed record FreeSceneIcon(string Key, string Glyph);

/// <summary>
/// Icônes au choix pour une scène libre. Glyphes de la police RPG Awesome (celle du bouton feu de
/// camp) plutôt que des emojis : ils restent dorés et identiques d'un appareil à l'autre. La clé, et
/// non le glyphe, est enregistrée (Scene.Icon) pour pouvoir changer de police sans casser les données.
/// </summary>
public static class FreeSceneIcons
{
    public const string DefaultKey = "campfire";

    public static IReadOnlyList<FreeSceneIcon> All { get; } = new[]
    {
        new FreeSceneIcon("campfire", RpgFont.RaCampfire),
        new FreeSceneIcon("swords", RpgFont.RaCrossedSwords),
        new FreeSceneIcon("tavern", RpgFont.RaBeer),
        new FreeSceneIcon("market", RpgFont.RaGoldBar),
        new FreeSceneIcon("castle", RpgFont.RaCastleFlag),
        new FreeSceneIcon("forest", RpgFont.RaPineTree),
        new FreeSceneIcon("mountains", RpgFont.RaMountains),
        new FreeSceneIcon("sea", RpgFont.RaFastShip),
        new FreeSceneIcon("dungeon", RpgFont.RaDeathSkull),
        new FreeSceneIcon("dragon", RpgFont.RaDragon),
        new FreeSceneIcon("court", RpgFont.RaCrown),
        new FreeSceneIcon("magic", RpgFont.RaCrystalBall),
    };

    /// <summary>Glyphe d'une clé ; feu de camp pour une clé vide ou inconnue (première scène libre, d'avant les icônes).</summary>
    public static string GlyphFor(string? key) =>
        All.FirstOrDefault(i => i.Key == key)?.Glyph ?? RpgFont.RaCampfire;
}
