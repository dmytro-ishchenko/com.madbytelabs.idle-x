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
        public static DialogueCatalog Pilot => s_pilot ? s_pilot : s_pilot = CreatePilot();

#if UNITY_EDITOR
        public const string AtlasPath = "Assets/Editor/Narrative/" + AtlasFile;
        public const string ScriptPath = "../Docs/" + ScriptFile;
        private static DialogueCatalog s_catalog;
        internal static DialogueCatalog Catalog => s_catalog ? s_catalog : s_catalog = CreateReview();
        internal static bool IsPreview(DialogueCatalog catalog) => catalog && (catalog == s_catalog || catalog == s_pilot);

        // Review a deep copy. The authoring assets and the release approval gate stay untouched.
        private static DialogueCatalog CreateReview()
        {
            var source = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueCatalog>(DialogueCatalog.AuthoringPath);
            if (!source || !source.Cast)
                return null;

            var pack = Object.Instantiate(source);
            pack.Cast = Object.Instantiate(source.Cast);
            // The review set uses no gated facts. Never approve the draft lore database here.
            pack.Lore = ScriptableObject.CreateInstance<FactCatalog>();
            pack.hideFlags = pack.Cast.hideFlags = pack.Lore.hideFlags = HideFlags.HideAndDontSave;
            var atlas = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            string[] cells = { "speaker.marcus", "speaker.nora", "speaker.tessa", "speaker.ruth", "speaker.iris",
                "speaker.mara", "speaker.elias", "speaker.arthur", "speaker.viktor" };
            foreach (var person in pack.Cast.Characters)
            {
                int cell = System.Array.IndexOf(cells, person.Id);
                if (cell < 0)
                    continue;
                person.Portrait = person.Portrait ? person.Portrait : Portrait(atlas, cell);
                person.Status = Approval.Approved;
            }
            foreach (var line in pack.Lines)
            {
                if (line.Status != Approval.InReview)
                    continue;
                line.Status = Approval.Approved;
                // The editor ledger already contains the pilot and the original single-line IDs.
                string slot = line.Id.Substring(line.Id.LastIndexOf('.') + 1);
                line.Id = "preview." + line.EventKey + (slot == "001" ? "" : "." + slot.Substring(1));
            }
            return pack;
        }
#endif

        private static Sprite Portrait(Texture2D atlas, int cell)
        {
            float w = atlas.width / 3f, h = atlas.height / 3f;
            var portrait = Sprite.Create(atlas, new Rect(cell % 3 * w, (2 - cell / 3) * h, w, h),
                new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            portrait.hideFlags = HideFlags.HideAndDontSave;
            return portrait;
        }

        private static DialogueCatalog CreatePilot()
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
                string speaker = "speaker." + name.ToLowerInvariant();
                people.Add(new NarrativeCharacter
                {
                    Id = speaker, Status = Approval.Approved, Portrait = Portrait(atlas, i), Names = English(name),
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

            pack.Cast.Characters = people.ToArray();
            pack.Lines = lines.ToArray();
            return pack;
        }
    }
}
#endif
