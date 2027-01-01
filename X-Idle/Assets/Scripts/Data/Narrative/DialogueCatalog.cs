using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Data.Narrative
{
    [CreateAssetMenu(menuName = "AFTER/Narrative/Dialogue")]
    public sealed class DialogueCatalog : NarrativeCatalog
    {
        public const string AuthoringPath = "Assets/AssetDataBase/Narrative/Dialogue.asset";
        public const string StoryClue = "story.clue";

        internal static DialogueCatalog Load()
        {
#if AFTER_NARRATIVE_PILOT && !UNITY_EDITOR
            return DialoguePreview.Pilot;
#else
            var pack = Resources.Load<DialogueCatalog>("Narrative/Dialogue");
#if UNITY_EDITOR
            // Authoring assets stay outside player builds until the approved pack is staged.
            if (!pack)
                pack = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueCatalog>(AuthoringPath);
#endif
            return pack;
#endif
        }

        public CharacterCatalog Cast;
        public FactCatalog Lore;
        public string[] Locales = { "en" };
        public DialogueLine[] Lines = Array.Empty<DialogueLine>();

        // A mandatory clue must be reachable using only main-story progress, including indirect facts.
        public static bool IndependentClue(DialogueLine line, ISet<string> external,
            IReadOnlyDictionary<string, StoryFact> facts)
        {
            if (line.RequiredFlags == null || line.RequiredFlags.Length == 0 ||
                !line.RequiredFlags.All(external.Contains) || line.RequiredDialogueIds?.Length != 0 ||
                line.SourceFactIds == null)
                return false;

            var remaining = new Stack<string>(line.SourceFactIds);
            var visited = new HashSet<string>();
            while (remaining.Count > 0)
            {
                string id = remaining.Pop();
                if (!visited.Add(id))
                    continue;
                if (id == null || !facts.TryGetValue(id, out var fact) || fact.RequiredFlags == null ||
                    !fact.RequiredFlags.All(external.Contains) || fact.RequiredFactIds == null)
                    return false;
                foreach (string prior in fact.RequiredFactIds)
                    remaining.Push(prior);
            }
            return true;
        }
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
