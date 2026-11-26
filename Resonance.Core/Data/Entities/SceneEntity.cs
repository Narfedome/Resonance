using SQLite;
using System;
using System.Collections.Generic;
using System.Text;

namespace Resonance.Data.Entities
{
    public class SceneEntity : IPositioned
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public int SessionId { get; set; }

        public string Title { get; set; } = string.Empty;

        public int Position { get; set; }

        // Scènes libres (SessionId = 0) uniquement : icône choisie à la création (clé de
        // FreeSceneIcons côté appli) et étoile "favorite" (raccourci du bouton feu de camp du mixeur).
        public string Icon { get; set; } = string.Empty;

        public bool IsFavorite { get; set; }
    }
}
