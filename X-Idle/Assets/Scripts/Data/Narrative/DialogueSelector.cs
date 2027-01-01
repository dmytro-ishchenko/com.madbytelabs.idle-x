using System;
using System.Collections.Generic;
using System.Linq;

namespace Data.Narrative
{
    internal sealed class DialogueSelector
    {
        private readonly Dictionary<string, DialogueLine> m_lines;
        private readonly Dictionary<string, NarrativeCharacter> m_cast;
        private readonly string m_sourceLocale;
        private readonly Dictionary<string, StoryFact> m_facts;
        private readonly HashSet<string> m_external;
        private readonly ILookup<string, DialogueLine> m_pools;

        internal static DialogueSelector Create(DialogueCatalog catalog, DialogueLine[] milestones = null)
        {
            if (!catalog || !catalog.Cast || !catalog.Lore || catalog.Lines == null || catalog.Lines.Length == 0 ||
                catalog.Locales == null || catalog.Locales.Length == 0 || catalog.Locales.Any(string.IsNullOrWhiteSpace))
                return null;

            foreach (var part in new NarrativeCatalog[] { catalog, catalog.Cast, catalog.Lore })
                if (part.SchemaVersion != NarrativeCatalog.CurrentSchema ||
                    part.ContentVersion != NarrativeCatalog.CurrentContentVersion)
                    return null;

            var selector = new DialogueSelector(catalog, milestones);
            return selector.m_lines.Count == 0 ? null : selector;
        }

        private DialogueSelector(DialogueCatalog catalog, DialogueLine[] milestones)
        {
            m_external = new HashSet<string>((catalog.Lore.ExternalFlags ?? Array.Empty<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id)));
            var retired = new HashSet<string>();
            foreach (var part in new NarrativeCatalog[] { catalog, catalog.Cast, catalog.Lore })
                retired.UnionWith(part.RetiredIds ?? Array.Empty<string>());

            // The approved source stays in the save. UI language never participates in selection.
            m_sourceLocale = catalog.Locales[0];
            m_cast = Approved(catalog.Cast.Characters, retired)
                .Where(c => c.Portrait && Translated(c.Names) && Translated(c.Roles))
                .ToDictionary(c => c.Id);
            m_facts = Approved(catalog.Lore.Facts, retired).ToDictionary(f => f.Id);
            var lines = catalog.Lines.Where(l => l != null && !RestorationStory.IsLine(l.Id) &&
                l.EventKey != RestorationStory.EventKey);
            if (milestones != null)
                lines = lines.Concat(milestones.Where(l => l != null && RestorationStory.IsLine(l.Id) &&
                    l.EventKey == RestorationStory.EventKey && l.RequiredDialogueIds?.Length == 0 &&
                    l.RequiredFlags?.Length == 0 && l.GrantedFlags?.Length == 0 && l.SourceFactIds?.Length > 0));
            m_lines = Approved(lines.ToArray(), retired)
                .Where(l => !string.IsNullOrWhiteSpace(l.EventKey) && m_cast.ContainsKey(l.SpeakerId ?? "") &&
                            l.Weight > 0 && System.Enum.IsDefined(typeof(DialogueCategory), l.Category) &&
                            Translated(l.Translations) && l.GrantedFlags != null &&
                            !l.GrantedFlags.Any(f => string.IsNullOrWhiteSpace(f) || IsExternalFlag(f)) &&
                            (l.EventKey != DialogueCatalog.StoryClue ||
                             DialogueCatalog.IndependentClue(l, m_external, m_facts)))
                .ToDictionary(l => l.Id);
            m_pools = m_lines.Values.Where(l => l.EventKey != RestorationStory.EventKey)
                .OrderBy(l => l.Id, StringComparer.Ordinal).ToLookup(l => l.EventKey);

            bool Translated(Translation[] translations) => translations != null &&
                catalog.Locales.All(locale => translations.Count(t => t != null && t.Locale == locale &&
                    !string.IsNullOrWhiteSpace(t.Text)) == 1);
        }

        private static IEnumerable<T> Approved<T>(T[] records, HashSet<string> retired) where T : NarrativeEntry =>
            (records ?? Array.Empty<T>()).Where(r => r != null && !string.IsNullOrWhiteSpace(r.Id))
                .GroupBy(r => r.Id).Where(group => group.Count() == 1).Select(group => group.First())
                .Where(r => !retired.Contains(r.Id) && r.Status is Approval.Approved or Approval.Published);

        internal DialogueDecision Milestone(string id, DialogueProgress progress)
        {
            if (!TryGetLine(id, out var line) || line.EventKey != RestorationStory.EventKey ||
                !Eligible(line, progress)) return null;
            var speaker = m_cast[line.SpeakerId];
            var copy = new JournalText(line.SpeakerId, Local(speaker.Names), Local(speaker.Roles),
                Local(line.Translations));
            return new DialogueDecision(DialogueDecision.CluePrefix + id, DialogueResult.Reserved,
                id, NarrativeCatalog.CurrentContentVersion, copy);
        }

        private string Local(Translation[] values)
        {
            foreach (var value in values)
                if (value?.Locale == m_sourceLocale)
                    return value.Text;
            throw new InvalidOperationException("Missing approved narrative source.");
        }

        // Old saves carry the approved original but no per-line revision. Never apply a newer
        // translation or its story flags to an archived copy of a different revision.
        internal DialogueLine CurrentLine(DialogueDecision decision, NarrativeEvent entry)
        {
            string expectedKey = entry?.EventKey ?? (RestorationStory.IsLine(decision.LineId)
                ? RestorationStory.EventKey : DialogueCatalog.StoryClue);
            if (decision.ContentVersion != NarrativeCatalog.CurrentContentVersion ||
                !TryGetLine(decision.LineId, out var line) || line.EventKey != expectedKey)
                return null;
            if (decision.Copy is { } copy &&
                (copy.SpeakerId != line.SpeakerId || copy.Text != Local(line.Translations)))
                return null;
            return line;
        }

        internal DialogueCard Card(DialogueDecision decision, NarrativeEvent entry, string site = null)
        {
            var line = CurrentLine(decision, entry);
            if (line == null)
                return null;

            if (RestorationStory.IsLine(line.Id) && decision.Copy is { } copy)
                return new DialogueCard(line.Id, site, Portrait(copy.SpeakerId), copy.SpeakerId,
                    copy.Speaker, copy.Role, copy.Text);

            var speaker = m_cast[line.SpeakerId];
            return new DialogueCard(line.Id, entry?.PlotId, speaker.Portrait, speaker.Id,
                Local(speaker.Names), Local(speaker.Roles), Local(line.Translations));
        }

        internal JournalText Capture(DialogueDecision decision, NarrativeEvent entry)
        {
            var card = Card(decision, entry);
            if (card == null)
                return null;
            return new JournalText(card.SpeakerId, card.Speaker, card.Role, card.Text);
        }

        internal UnityEngine.Sprite Portrait(string speakerId) =>
            m_cast.TryGetValue(speakerId, out var speaker) ? speaker.Portrait : null;

        internal bool IsExternalFlag(string flag) => m_external.Contains(flag);
        internal bool TryGetLine(string id, out DialogueLine line) => m_lines.TryGetValue(id, out line);

        internal IEnumerable<DialogueLine> EligibleClues(DialogueProgress progress) =>
            m_pools[DialogueCatalog.StoryClue].Where(l => !progress.Reserved(l.Id) && Eligible(l, progress));

        internal DialogueDecision Select(NarrativeEvent entry, DialogueProgress progress, string seed)
        {
            var pool = m_pools[entry.EventKey];
            var candidates = new List<DialogueLine>();
            long total = 0;
            bool exhausted = pool.Any();
            foreach (var line in pool)
            {
                if (progress.Reserved(line.Id))
                    continue;
                exhausted = false;
                if (entry.ContentVersion != NarrativeCatalog.CurrentContentVersion || !Eligible(line, progress))
                    continue;
                candidates.Add(line);
                total += line.Weight;
            }

            if (total == 0)
                return new DialogueDecision(entry.EventId, exhausted ? DialogueResult.Exhausted : DialogueResult.Gated,
                    null, entry.ContentVersion);

            long ticket = Ticket(seed, entry.EventId, total);
            foreach (var line in candidates)
            {
                ticket -= line.Weight;
                if (ticket < 0)
                    return new DialogueDecision(entry.EventId, DialogueResult.Reserved, line.Id, entry.ContentVersion);
            }
            throw new InvalidOperationException("Dialogue ticket outside the weighted pool.");
        }

        // Stable across platforms, catalog order and unrelated Unity random calls.
        private static long Ticket(string seed, string eventId, long total)
        {
            unchecked
            {
                ulong value = 14695981039346656037UL;
                foreach (char ch in seed + eventId)
                    value = (value ^ ch) * 1099511628211UL;
                return (long)(value % (ulong)total);
            }
        }

        private bool Eligible(DialogueLine line, DialogueProgress progress)
        {
            if (!StageAllows(line.MinimumStage, progress) ||
                line.RequiredFlags == null || !line.RequiredFlags.All(progress.HasFlag) ||
                line.RequiredDialogueIds == null || !line.RequiredDialogueIds.All(progress.Presented) ||
                line.SourceFactIds == null)
                return false;

            var path = new HashSet<string>();
            foreach (var id in line.SourceFactIds)
                if (!Available(id) || m_facts[id].KnownBy == null || !m_facts[id].KnownBy.Contains(line.SpeakerId))
                    return false;
            return true;

            bool Available(string id)
            {
                if (id == null || !m_facts.TryGetValue(id, out var fact) || !path.Add(id) ||
                    !StageAllows(fact.MinimumStage, progress) || fact.RequiredFlags == null ||
                    !fact.RequiredFlags.All(progress.HasFlag) || fact.RequiredFactIds == null ||
                    !fact.RequiredFactIds.All(Available))
                    return false;
                path.Remove(id);
                return true;
            }
        }

        private static bool StageAllows(RevealStage minimum, DialogueProgress progress) =>
            System.Enum.IsDefined(typeof(RevealStage), minimum) && minimum <= progress.Stage;
    }
}
