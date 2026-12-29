#if UNITY_EDITOR || AFTER_NARRATIVE_PILOT
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Data.Narrative
{
    // Only the isolated in-memory preview uses Approved to exercise the normal selector.
    public static class DialoguePreview
    {
        public const string AtlasFile = "TemporaryPortraits.png";
        public const string ScriptFile = "NarrativePilot.tsv";
        private static DialogueCatalog s_pilot;
        public static DialogueCatalog Pilot => s_pilot ? s_pilot : s_pilot = Create(true);

#if UNITY_EDITOR
        public const string AtlasPath = "Assets/Editor/Narrative/" + AtlasFile;
        public const string ScriptPath = "../Docs/" + ScriptFile;
        private static DialogueCatalog s_catalog;
        internal static DialogueCatalog Catalog => s_catalog ? s_catalog : s_catalog = Create(false);
        internal static bool IsPreview(DialogueCatalog catalog) => catalog && (catalog == s_catalog || catalog == s_pilot);
#endif

        private static DialogueCatalog Create(bool pilotOnly)
        {
#if UNITY_EDITOR
            var atlas = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            string script = ScriptPath;
#else
            var atlas = new Texture2D(2, 2);
            string folder = Application.streamingAssetsPath;
            if (!atlas.LoadImage(File.ReadAllBytes(Path.Combine(folder, AtlasFile))))
                throw new InvalidDataException("Cannot decode pilot portraits.");
            string script = Path.Combine(folder, ScriptFile);
#endif
            if (!atlas)
                throw new InvalidDataException("Missing pilot portraits.");

            var pack = ScriptableObject.CreateInstance<DialogueCatalog>();
            pack.Cast = ScriptableObject.CreateInstance<CharacterCatalog>();
            pack.Lore = ScriptableObject.CreateInstance<FactCatalog>();
            pack.hideFlags = pack.Cast.hideFlags = pack.Lore.hideFlags = HideFlags.HideAndDontSave;
            var people = new List<NarrativeCharacter>();
            var lines = new List<DialogueLine>();
            Translation[] English(string text) => new[] { new Translation { Locale = "en", Text = text } };

            var rows = File.ReadAllLines(script);
            if (rows.Length == 0 || rows[0] != "line_id\tevent_key\tspeaker_id\ten")
                throw new InvalidDataException("Unexpected pilot header.");
            foreach (var row in rows.Skip(1))
            {
                var fields = row.Split('\t');
                if (fields.Length != 4 || !fields[0].StartsWith("preview.", System.StringComparison.Ordinal))
                    throw new InvalidDataException("Invalid pilot row: " + row);
                lines.Add(new DialogueLine
                {
                    Id = fields[0], EventKey = fields[1], SpeakerId = fields[2], Status = Approval.Approved,
                    Translations = English(fields[3])
                });
            }

            void Add(int i, string name, string role, string dossier, string comic = null)
            {
                float w = atlas.width / 3f, h = atlas.height / 3f;
                var portrait = Sprite.Create(atlas, new Rect(i % 3 * w, (2 - i / 3) * h, w, h),
                    new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                portrait.hideFlags = HideFlags.HideAndDontSave;
                string speaker = "speaker." + name.ToLowerInvariant();
                people.Add(new NarrativeCharacter
                {
                    Id = speaker, Status = Approval.Approved, Portrait = portrait, Names = English(name),
                    Roles = English(role), SourceUrl = dossier, ComicId = comic
                });
                foreach (var line in lines.Where(l => l.SpeakerId == speaker))
                    line.SourceUrl = dossier;
            }

            const string notion = "https://app.notion.com/p/";
            Add(0, "Marcus", "HQ Coordinator", notion + "4447ba91531781a0903ce393fc9e57ab");
            Add(2, "Tessa", "Power Technician", notion + "4447ba915317810eb1ccdfe5683e8054");
            Add(6, "Elias", "Water Station Operator", notion + "4447ba915317815aa0e6cdaa437bae87", "CHR-002");
            Add(8, "Viktor", "Pathfinder", notion + "4447ba91531781e49d09f12c79465972");

#if UNITY_EDITOR
            // Keep the single-line samples for the other keys in interactive Editor sessions only.
            if (!pilotOnly)
            {
                void Sample(int index, string name, string role, string building, string opening, string upgrade,
                    string removed)
                {
                    if (role != null)
                        Add(index, name, role, null);
                    void Line(string key, string copy)
                    {
                        if (copy != null)
                            lines.Add(new DialogueLine
                            {
                                Id = "preview." + key, EventKey = key, Status = Approval.Approved,
                                SpeakerId = "speaker." + name.ToLowerInvariant(), Translations = English(copy)
                            });
                    }
                    Line("build." + building, opening);
                    Line("dismantle." + building, removed);
                    int max = building is "MainBuilding" or "RadioTower" ? 5 : 20;
                    for (int level = building is "EnergyFarm" or "WaterExtractor" ? 3 : 2; level <= max; level++)
                        Line($"upgrade.{building}.{level}", upgrade);
                }
                Sample(0, "Marcus", null, "MainBuilding", null,
                    "We’ve got room for another planning table. Bring the maps.", null);
                Sample(2, "Tessa", null, "EnergyFarm", null, "The new connections are holding steady.", null);
                Sample(6, "Elias", null, "WaterExtractor", null, "The flow is steady again.", null);
                Sample(1, "Nora", "Supply Runner", "Warehouse", "A dry roof. Now I can put the supplies down.",
                    "I’ll mark the new shelves before the next delivery.", "I’ll take the last crate.");
                Sample(3, "Ruth", "Grower", "Greenhouse", "I saved some seeds for this very day.",
                    "More beds. I’ll start with the beans.", "I’ve moved the seedlings out of the way.");
                Sample(4, "Iris", "Radio Operator", "RadioTower", "Radio check. Can you hear me down there?",
                    "That cleared up the static.", "Signing off for now.");
                Sample(5, "Mara", "Scavenger", "ScrapYard", "Put the copper in its own pile. We’ll need it.",
                    "Now we can sort the heavy pieces here.", "I kept the good parts.");
                Sample(7, "Arthur", "Mechanic", "Workshop", "A proper workbench. Hand me that wrench.",
                    "I can finally fit the vise next to the press.", "All my tools are packed.");
            }
#endif

            pack.Cast.Characters = people.ToArray();
            pack.Lines = lines.ToArray();
            return pack;
        }
    }
}
#endif
