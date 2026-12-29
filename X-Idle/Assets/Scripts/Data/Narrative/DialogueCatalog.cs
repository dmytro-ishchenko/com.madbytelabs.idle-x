using System;
using UnityEngine;

namespace Data.Narrative
{
    [CreateAssetMenu(menuName = "AFTER/Narrative/Dialogue")]
    public sealed class DialogueCatalog : NarrativeCatalog
    {
        public CharacterCatalog Cast;
        public FactCatalog Lore;
        public string[] Locales = { "en" };
        public DialogueLine[] Lines = Array.Empty<DialogueLine>();
    }

    public enum DialogueCategory { EverydayLife, WorldLore, PersonalStory, RumorsAndNews, HumorAndTales, Relations }

    [Serializable]
    public sealed class DialogueLine : NarrativeEntry
    {
        // Id is also the localization key. EventKey matches NarrativeCoverage.csv exactly.
        public string EventKey;
        public string SpeakerId;
        public DialogueCategory Category;
        [Min(1)] public int Weight = 1;
        public RevealStage MinimumStage;
        public string[] SourceFactIds = Array.Empty<string>();
        public string[] RequiredDialogueIds = Array.Empty<string>();
        public string[] RequiredFlags = Array.Empty<string>();
        public string[] GrantedFlags = Array.Empty<string>();
        public Translation[] Translations = Array.Empty<Translation>();
    }
}
