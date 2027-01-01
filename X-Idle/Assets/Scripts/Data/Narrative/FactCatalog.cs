using System;
using UnityEngine;

namespace Data.Narrative
{
    [CreateAssetMenu(menuName = "AFTER/Narrative/Facts")]
    public sealed class FactCatalog : NarrativeCatalog
    {
        public StoryFact[] Facts = Array.Empty<StoryFact>();
        // Flags supplied by the main story, independent of optional dialogue.
        public string[] ExternalFlags = Array.Empty<string>();
    }

    [Serializable]
    public sealed class StoryFact : NarrativeEntry
    {
        [TextArea] public string Summary;
        public RevealStage MinimumStage;
        public string[] KnownBy = Array.Empty<string>();
        public string[] RequiredFactIds = Array.Empty<string>();
        public string[] RequiredFlags = Array.Empty<string>();
    }
}
