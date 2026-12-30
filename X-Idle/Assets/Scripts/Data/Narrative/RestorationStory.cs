using System;
using Data.Restoration;
using District = Data.Enum.DistrictName;
using Newtonsoft.Json;
using UnityEngine;

namespace Data.Narrative
{
    // The city checkpoint is the only source of this event. It never enters a weighted pool.
    internal sealed class RestorationStory
    {
        internal const string EventKey = "story.restoration";
        private const string Prefix = EventKey + ".";
        public DialogueLine[] Lines = Array.Empty<DialogueLine>();

        internal static string Id(string objective) => Prefix + objective;
        internal static bool IsLine(string id) => id?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static string Context(string id)
        {
            if (!IsLine(id)) return null;
            var number = id.Substring(Prefix.Length).PadLeft(2, '0');
            return "Restoration " + number + (number == "05" ? "  /  First Signal" : "");
        }

        // A global story can play in either district. On site, wait for the local clearance effect.
        internal static string Site(string id, RestorationCatalog catalog, District district)
        {
            if (!IsLine(id) || !catalog || catalog.Objectives == null) return null;
            string objective = id.Substring(Prefix.Length);
            var goal = Array.Find(catalog.Objectives, o => o?.Id == objective);
            return goal?.Territory == null ? null : Array.Find(goal.Territory, t =>
                t != null && t.Check == TerritoryCheck.OpenPlot && t.District == district)?.PlotId;
        }

        internal static DialogueLine[] Load()
        {
            var source = Resources.Load<TextAsset>("Restoration/Story");
#if UNITY_EDITOR
            if (!source)
                source = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/AssetDataBase/Restoration/Story.json");
#endif
            if (!source) return Array.Empty<DialogueLine>();
            try
            {
                var lines = JsonConvert.DeserializeObject<RestorationStory>(source.text)?.Lines;
                if (lines == null) return Array.Empty<DialogueLine>();
                foreach (var line in lines)
                    if (line != null) line.EventKey = EventKey;
                return lines;
            }
            catch (JsonException)
            {
                Debug.LogWarning("Restoration story data is invalid. Keeping pending milestones.");
                return Array.Empty<DialogueLine>();
            }
        }

        // Only mutate the candidate snapshot. A failed save must not consume a line or expose its text.
        internal static void Stage(RestorationSave progress, DialogueSave ledger, DialogueProgress live,
            DialogueSelector selector)
        {
            if (selector == null || ledger == null) return;
            foreach (var completion in progress.Completed)
            {
                if (!completion.StoryPending) continue;
                var id = Id(completion.ObjectiveId);
                if (!live.Reserved(id))
                {
                    var decision = selector.Milestone(id, live);
                    // A missing or gated earlier chapter must not reveal later chapters.
                    if (decision == null) break;
                    ledger.Decisions.Add(decision);
                }
                completion.StoryPending = false;
            }
        }
    }
}
