using System;
using UnityEngine;

namespace Data.Narrative
{
    [CreateAssetMenu(menuName = "AFTER/Narrative/Characters")]
    public sealed class CharacterCatalog : NarrativeCatalog
    {
        public NarrativeCharacter[] Characters = Array.Empty<NarrativeCharacter>();
    }

    [Serializable]
    public sealed class NarrativeCharacter : NarrativeEntry
    {
        public string ComicId;
        public Sprite Portrait;
        public Translation[] Names = Array.Empty<Translation>();
        public Translation[] Roles = Array.Empty<Translation>();
    }
}
