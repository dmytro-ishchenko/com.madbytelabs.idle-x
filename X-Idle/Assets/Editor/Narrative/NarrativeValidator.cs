using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Data.Narrative;

namespace After.Narrative.Editor
{
    public sealed class NarrativeValidator
    {
        public const int LinesPerEvent = 10;

        public sealed class Pool
        {
            public string SpeakerId;
            public int Authored;
            public int Approved;
            public int InitiallyEligible;
        }

        private readonly List<string> m_errors = new();
        private readonly Dictionary<string, Pool> m_pools = new();
        private readonly HashSet<string> m_ids = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> m_locales = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<(string, string), string> m_textOwners = new();
        private readonly Dictionary<string, NarrativeCharacter> m_cast = new();
        private readonly Dictionary<string, StoryFact> m_facts = new();
        private readonly Dictionary<string, DialogueLine> m_lines = new();

        public IReadOnlyList<string> Errors => m_errors;
        public IReadOnlyDictionary<string, Pool> Pools => m_pools;
        public bool IsValid => m_errors.Count == 0;

        private NarrativeValidator() { }

        public static NarrativeValidator Check(DialogueCatalog catalog, IReadOnlyDictionary<string, string> manifest)
        {
            var result = new NarrativeValidator();
            result.Validate(catalog, manifest);
            return result;
        }

        private void Validate(DialogueCatalog catalog, IReadOnlyDictionary<string, string> manifest)
        {
            if (!catalog || !catalog.Cast || !catalog.Lore || manifest == null || manifest.Count == 0)
            {
                m_errors.Add("Missing dialogue, cast, lore or coverage manifest.");
                return;
            }

            foreach (var pair in manifest)
                m_pools.Add(pair.Key, new Pool { SpeakerId = pair.Value });

            foreach (var asset in new NarrativeCatalog[] { catalog, catalog.Cast, catalog.Lore })
            {
                if (asset.SchemaVersion != NarrativeCatalog.CurrentSchema || asset.ContentVersion <= 0 ||
                    asset.ContentVersion != catalog.ContentVersion)
                    m_errors.Add($"{asset.name}: unsupported schema or mismatched content version.");
                foreach (string id in Items(asset.RetiredIds))
                    Reserve(id);
            }

            foreach (string locale in Items(catalog.Locales))
            {
                if (!Regex.IsMatch(locale ?? "", @"\A[a-z]{2,3}(-[A-Za-z0-9]{2,8})*\z") || !m_locales.Add(locale))
                    m_errors.Add($"Invalid or duplicate locale '{locale}'.");
            }
            if (m_locales.Count == 0)
                m_errors.Add("At least one locale is required.");

            Index(catalog.Cast.Characters, m_cast);
            Index(catalog.Lore.Facts, m_facts);
            Index(catalog.Lines, m_lines);
            CheckCast(manifest.Values);
            CheckFacts();
            CheckLines();
            CheckPrerequisites(catalog.Lore.ExternalFlags);

            foreach (var pair in m_pools)
            {
                var pool = pair.Value;
                if (pool.Authored != LinesPerEvent || pool.Approved != LinesPerEvent)
                    m_errors.Add($"{pair.Key}: expected {LinesPerEvent} approved lines, got " +
                        $"{pool.Approved} approved / {pool.Authored} authored.");
                else if (pool.InitiallyEligible == 0)
                    m_errors.Add($"{pair.Key}: no eligible opening line.");
            }
        }

        private static T[] Items<T>(T[] items) => items ?? Array.Empty<T>();

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && Regex.IsMatch(id, @"\A[a-zA-Z0-9_-]+(\.[a-zA-Z0-9_-]+)*\z");

        private bool Reserve(string id)
        {
            if (ValidId(id) && m_ids.Add(id))
                return true;
            m_errors.Add($"Invalid, duplicate or retired ID '{id}'.");
            return false;
        }

        private static bool Approved(NarrativeEntry item) =>
            item.Status is Approval.Approved or Approval.Published;

        private void Index<T>(T[] entries, Dictionary<string, T> index) where T : NarrativeEntry
        {
            foreach (var item in Items(entries))
            {
                if (!Reserve(item?.Id))
                    continue;
                index.Add(item.Id, item);
                if (!Approved(item))
                    m_errors.Add($"{item.Id}: {item.Status} is not approved for release.");
                if (!Uri.TryCreate(item.SourceUrl, UriKind.Absolute, out var url) ||
                    url.Scheme is not ("https" or "http") || string.IsNullOrWhiteSpace(url.Host))
                    m_errors.Add($"{item.Id}: missing or invalid source URL.");
            }
        }

        private void CheckCast(IEnumerable<string> speakers)
        {
            var assigned = new HashSet<string>(speakers);
            foreach (string id in assigned)
                if (!m_cast.ContainsKey(id))
                    m_errors.Add($"Missing speaker {id}.");

            var comics = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var person in m_cast.Values)
            {
                if (!assigned.Contains(person.Id))
                    m_errors.Add($"{person.Id}: speaker outside the launch manifest.");
                if (!string.IsNullOrEmpty(person.ComicId) && !comics.Add(person.ComicId))
                    m_errors.Add($"{person.Id}: duplicate comic ID {person.ComicId}.");
                if (!person.Portrait)
                    m_errors.Add($"{person.Id}: missing portrait.");
                CheckTranslations(person.Id + " name", person.Names);
                CheckTranslations(person.Id + " role", person.Roles);
            }
        }

        private void CheckTranslations(string id, Translation[] translations, bool dialogue = false)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in Items(translations))
            {
                string locale = entry?.Locale;
                if (locale == null || !m_locales.Contains(locale) || !seen.Add(locale) ||
                    string.IsNullOrWhiteSpace(entry.Text))
                {
                    m_errors.Add($"{id}: unknown, duplicate or blank translation '{locale}'.");
                    continue;
                }
                if (!dialogue)
                    continue;
                string normalized = Regex.Replace(entry.Text.Normalize(NormalizationForm.FormKC).Trim(),
                    @"\s+", " ").ToUpperInvariant();
                var key = (locale.ToLowerInvariant(), normalized);
                if (!m_textOwners.TryAdd(key, id))
                    m_errors.Add($"{id}: duplicate text in {locale} with {m_textOwners[key]}.");
            }
            foreach (string locale in m_locales.Except(seen, StringComparer.OrdinalIgnoreCase))
                m_errors.Add($"{id}: missing translation '{locale}'.");
        }

        private void CheckFacts()
        {
            foreach (var fact in m_facts.Values)
            {
                if (string.IsNullOrWhiteSpace(fact.Summary) || !Enum.IsDefined(typeof(RevealStage), fact.MinimumStage))
                    m_errors.Add($"{fact.Id}: invalid summary or reveal stage.");
                if (Items(fact.KnownBy).Length == 0)
                    m_errors.Add($"{fact.Id}: missing knowledge owner.");
                CheckReferences(fact.Id, fact.KnownBy, m_cast.Keys);
                CheckReferences(fact.Id, fact.RequiredFactIds, m_facts.Keys);
                foreach (string id in Items(fact.RequiredFactIds))
                    if (id != null && m_facts.TryGetValue(id, out var prior) && prior.MinimumStage > fact.MinimumStage)
                        m_errors.Add($"{fact.Id}: prerequisite {id} requires a later reveal stage.");
            }
        }

        private void CheckLines()
        {
            foreach (var line in m_lines.Values)
            {
                bool clue = line.EventKey == DialogueCatalog.StoryClue;
                if (!m_pools.TryGetValue(line.EventKey ?? "", out var pool) && !clue)
                {
                    m_errors.Add($"{line.Id}: unknown event {line.EventKey}.");
                    continue;
                }
                if (clue)
                {
                    if (!m_cast.ContainsKey(line.SpeakerId ?? ""))
                        m_errors.Add($"{line.Id}: unknown story clue speaker.");
                }
                else
                    pool.Authored++;
                if (!clue && line.SpeakerId != pool.SpeakerId)
                    m_errors.Add($"{line.Id}: expected speaker {pool.SpeakerId} for {line.EventKey}.");
                if (line.Weight <= 0 || !Enum.IsDefined(typeof(DialogueCategory), line.Category) ||
                    !Enum.IsDefined(typeof(RevealStage), line.MinimumStage))
                    m_errors.Add($"{line.Id}: invalid weight, category or reveal stage.");
                CheckTranslations(line.Id, line.Translations, dialogue: true);
                CheckReferences(line.Id, line.SourceFactIds, m_facts.Keys);
                CheckReferences(line.Id, line.RequiredDialogueIds, m_lines.Keys);

                if (line.EventKey == NarrativeManifest.Introduction && Items(line.RequiredDialogueIds).Length != 0)
                    m_errors.Add($"{line.Id}: the first introduction cannot depend on earlier dialogue.");

                foreach (string id in Items(line.SourceFactIds))
                {
                    if (id == null || !m_facts.TryGetValue(id, out var fact))
                        continue;
                    if (!Items(fact.KnownBy).Contains(line.SpeakerId))
                        m_errors.Add($"{line.Id}: speaker does not know {id}.");
                    if (line.MinimumStage < fact.MinimumStage)
                        m_errors.Add($"{line.Id}: premature reveal of {id}.");
                }
                if (!clue && Approved(line))
                    pool.Approved++;
            }
        }

        private void CheckReferences(string owner, string[] references, ICollection<string> known)
        {
            var seen = new HashSet<string>();
            foreach (string id in Items(references))
                if (!ValidId(id) || !known.Contains(id) || !seen.Add(id))
                    m_errors.Add($"{owner}: unknown or repeated reference '{id}'.");
        }

        private void CheckPrerequisites(string[] externalFlags)
        {
            var external = new HashSet<string>(Items(externalFlags));
            if (external.Count != Items(externalFlags).Length)
                m_errors.Add("Duplicate external story flag.");
            var flags = new HashSet<string>(external);
            foreach (var line in m_lines.Values)
            {
                if (line.EventKey == DialogueCatalog.StoryClue &&
                    !DialogueCatalog.IndependentClue(line, external, m_facts))
                    m_errors.Add($"{line.Id}: story clue must depend only on external story flags and stage.");
                foreach (string flag in Items(line.GrantedFlags))
                    if (external.Contains(flag))
                        m_errors.Add($"{line.Id}: optional dialogue cannot grant external story flag '{flag}'.");
                flags.UnionWith(Items(line.GrantedFlags));
            }
            foreach (string flag in flags)
                if (!ValidId(flag))
                    m_errors.Add($"Invalid story flag '{flag}'.");
            foreach (var fact in m_facts.Values)
                CheckReferences(fact.Id, fact.RequiredFlags, flags);
            foreach (var line in m_lines.Values)
                CheckReferences(line.Id, line.RequiredFlags, flags);

            // No player flags or prior lines at launch. A second pass allows external story
            // progress and all stages, but still requires a reachable producer for every flag.
            var initial = Reachable(new HashSet<string>(), opening: true);
            foreach (var line in m_lines.Values)
                if (initial.Contains(line.Id) && m_pools.TryGetValue(line.EventKey ?? "", out var pool))
                    pool.InitiallyEligible++;

            var reachable = Reachable(external, opening: false);
            foreach (var entry in m_facts.Values.Cast<NarrativeEntry>().Concat(m_lines.Values))
                if (Approved(entry) && !reachable.Contains(entry.Id))
                    m_errors.Add($"{entry.Id}: cyclic or unreachable prerequisites.");
        }

        private HashSet<string> Reachable(HashSet<string> flags, bool opening)
        {
            var reached = new HashSet<string>();
            int previous;
            do
            {
                previous = reached.Count;
                foreach (var fact in m_facts.Values)
                {
                    if (!Approved(fact) || reached.Contains(fact.Id) ||
                        (opening && fact.MinimumStage != RevealStage.Recovery))
                        continue;
                    if (Items(fact.RequiredFactIds).All(reached.Contains) &&
                        Items(fact.RequiredFlags).All(flags.Contains))
                        reached.Add(fact.Id);
                }
                foreach (var line in m_lines.Values)
                {
                    if (!Approved(line) || reached.Contains(line.Id) ||
                        !m_cast.TryGetValue(line.SpeakerId ?? "", out var speaker) || !Approved(speaker) ||
                        (opening && (line.MinimumStage != RevealStage.Recovery ||
                            Items(line.RequiredDialogueIds).Length != 0)))
                        continue;
                    if (!Items(line.RequiredDialogueIds).All(reached.Contains) ||
                        !Items(line.SourceFactIds).All(reached.Contains) ||
                        !Items(line.RequiredFlags).All(flags.Contains))
                        continue;

                    reached.Add(line.Id);
                    if (!opening)
                        flags.UnionWith(Items(line.GrantedFlags));
                }
            } while (previous != reached.Count);
            return reached;
        }
    }
}
