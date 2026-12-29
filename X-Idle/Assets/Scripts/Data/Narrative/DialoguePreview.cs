#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Data.Narrative
{
    // Local staging only. Never edit the authoring assets or consume a release reservation.
    internal static class DialoguePreview
    {
        private static DialogueCatalog s_catalog;
        internal static DialogueCatalog Catalog => s_catalog ? s_catalog : s_catalog = Create();
        internal static bool IsPreview(DialogueCatalog catalog) => catalog && catalog == s_catalog;

        private static DialogueCatalog Create()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Narrative/TemporaryPortraits.png");
            if (!atlas)
                return null;

            var pack = ScriptableObject.CreateInstance<DialogueCatalog>();
            pack.Cast = ScriptableObject.CreateInstance<CharacterCatalog>();
            pack.Lore = ScriptableObject.CreateInstance<FactCatalog>();
            pack.hideFlags = pack.Cast.hideFlags = pack.Lore.hideFlags = HideFlags.HideAndDontSave;
            var people = new List<NarrativeCharacter>();
            var lines = new List<DialogueLine>();
            Translation[] English(string text) => new[] { new Translation { Locale = "en", Text = text } };

            void Add(string name, string role, string building, string opening, string upgrade, string removed)
            {
                int i = people.Count;
                float w = atlas.width / 3f, h = atlas.height / 3f;
                var portrait = Sprite.Create(atlas, new Rect(i % 3 * w, (2 - i / 3) * h, w, h),
                    new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                portrait.hideFlags = HideFlags.HideAndDontSave;
                string speaker = "speaker." + name.ToLowerInvariant();
                people.Add(new NarrativeCharacter
                {
                    Id = speaker, Status = Approval.Approved, Portrait = portrait, Names = English(name), Roles = English(role)
                });

                void Line(string key, string copy) => lines.Add(new DialogueLine
                {
                    Id = "preview." + key, EventKey = key, Status = Approval.Approved,
                    SpeakerId = speaker, Translations = English(copy)
                });

                if (building == null)
                {
                    Line("clear.rubble", opening);
                    return;
                }
                bool hq = building == "MainBuilding";
                Line(hq ? NarrativeEvent.HeadquartersKey : "build." + building, opening);
                if (!hq)
                    Line("dismantle." + building, removed);
                int max = hq || building == "RadioTower" ? 5 : 20;
                for (int level = 2; level <= max; level++)
                    Line($"upgrade.{building}.{level}", upgrade);
            }

            Add("Marcus", "HQ Coordinator", "MainBuilding",
                "I’m Marcus. See those dark windows? Let’s light them up, one block at a time.",
                "We’ve got room for another planning table. Bring the maps.", null);
            Add("Nora", "Supply Runner", "Warehouse", "A dry roof. Now I can put the supplies down.",
                "I’ll mark the new shelves before the next delivery.", "I’ll take the last crate.");
            Add("Tessa", "Power Technician", "EnergyFarm", "Hear that hum? We’ve got power.",
                "The new connections are holding steady.", "I’ve disconnected the last cable.");
            Add("Ruth", "Grower", "Greenhouse", "I saved some seeds for this very day.",
                "More beds. I’ll start with the beans.", "I’ve moved the seedlings out of the way.");
            Add("Iris", "Radio Operator", "RadioTower", "Radio check. Can you hear me down there?",
                "That cleared up the static.", "Signing off for now.");
            Add("Mara", "Scavenger", "ScrapYard", "Put the copper in its own pile. We’ll need it.",
                "Now we can sort the heavy pieces here.", "I kept the good parts.");
            Add("Elias", "Water Station Operator", "WaterExtractor", "The first bucket is for the crew.",
                "The flow is steady again.", "I drained the pipes before we took them down.");
            Add("Arthur", "Mechanic", "Workshop", "A proper workbench. Hand me that wrench.",
                "I can finally fit the vise next to the press.", "All my tools are packed.");
            Add("Viktor", "Pathfinder", null, "The way is clear. Watch your step on the loose gravel.", null, null);

            pack.Cast.Characters = people.ToArray();
            pack.Lines = lines.ToArray();
            return pack;
        }
    }
}
#endif
