using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Data.Narrative
{
    internal enum DialogueResult { Reserved, Gated, Exhausted }

    [JsonObject(ItemRequired = Required.Always)]
    internal sealed class DialogueDecision
    {
        internal const string CluePrefix = "story:";
        public string EventId { get; }
        public DialogueResult Result { get; }
        [JsonProperty(Required = Required.AllowNull)] public string LineId { get; }
        public int ContentVersion { get; }
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public JournalText Copy { get; }

        [JsonConstructor]
        internal DialogueDecision(string eventId, DialogueResult result, string lineId, int contentVersion,
            JournalText copy = null)
        {
            EventId = eventId;
            Result = result;
            LineId = lineId;
            ContentVersion = contentVersion;
            Copy = copy;
        }
    }

    [JsonObject(ItemRequired = Required.Always)]
    internal sealed class DialogueSave
    {
        public string Seed;
        public RevealStage Stage;
        public List<DialogueDecision> Decisions;
        public string[] Presented;
        [JsonProperty(Required = Required.Default)] public string[] Inbox;
        public string[] Flags;
        [JsonProperty(Required = Required.Default)] public string[] Read;
        [JsonProperty(Required = Required.Default)] public DialogueNotifications? Notifications;

        internal bool IsValid(List<NarrativeEvent> events, int schemaVersion)
        {
            if (!Guid.TryParseExact(Seed, "N", out var seed) || seed == Guid.Empty ||
                !System.Enum.IsDefined(typeof(RevealStage), Stage) || Decisions == null ||
                !Unique(Flags) || !Unique(Presented))
                return false;

            var versions = events.ToDictionary(e => e.EventId, e => e.ContentVersion);
            var processed = new HashSet<string>();
            var reserved = new HashSet<string>();
            foreach (var decision in Decisions)
            {
                if (decision == null || string.IsNullOrWhiteSpace(decision.EventId) ||
                    !processed.Add(decision.EventId) || decision.ContentVersion < 1 ||
                    !System.Enum.IsDefined(typeof(DialogueResult), decision.Result))
                    return false;

                if (decision.Result == DialogueResult.Reserved)
                {
                    if (string.IsNullOrWhiteSpace(decision.LineId) || !reserved.Add(decision.LineId) ||
                        decision.Copy?.IsValid == false)
                        return false;
                    if (decision.EventId == DialogueDecision.CluePrefix + decision.LineId)
                        continue;
                }
                else if (decision.LineId != null || decision.Copy != null)
                    return false;

                if (!versions.TryGetValue(decision.EventId, out int revision) || revision != decision.ContentVersion)
                    return false;
            }
            if (!Presented.All(reserved.Remove) || schemaVersion >= 5 && (!Unique(Inbox) || !Inbox.All(reserved.Contains)))
                return false;
            if (schemaVersion < 6)
                return true;
            var delivered = new HashSet<string>(Presented);
            delivered.UnionWith(Inbox);
            return Notifications.HasValue && System.Enum.IsDefined(typeof(DialogueNotifications), Notifications.Value) &&
                   Unique(Read) && Read.All(delivered.Contains);
        }

        private static bool Unique(string[] items) => items != null &&
            !items.Any(string.IsNullOrWhiteSpace) && items.Distinct().Count() == items.Length;
    }

    // One ledger per profile. A reservation consumes an ID, but cannot reveal story facts.
    internal sealed class DialogueProgress
    {
        private readonly string m_seed;
        private readonly List<DialogueDecision> m_decisions;
        private readonly HashSet<string> m_processed = new();
        private readonly HashSet<string> m_reserved = new();
        private readonly HashSet<string> m_presented;
        private readonly HashSet<string> m_inbox;
        private string m_showing;
        private readonly HashSet<string> m_read;
        private readonly Dictionary<string, string> m_latestByPlot = new();
        private int m_indexedEvents;
        private int m_indexedDecisions;
        private bool m_dirty = true;
        private NarrativeEventLog m_log;
        private DialogueSelector m_selector;

        internal DialogueNotifications Notifications { get; private set; }
        internal int UnreadCount { get; private set; }
        internal IReadOnlyList<JournalEntry> Entries { get; private set; } = Array.Empty<JournalEntry>();
        internal bool IsCurrent(string id) => id != null && id == m_showing;
        private readonly HashSet<string> m_flags;
        private int m_nextEvent;

        internal RevealStage Stage { get; private set; }
        internal IReadOnlyList<DialogueDecision> Pending { get; private set; }
        internal bool HasFlag(string flag) => m_flags.Contains(flag);
        internal bool Presented(string id) => m_presented.Contains(id);
        internal bool Reserved(string id) => m_reserved.Contains(id);

        internal DialogueProgress(DialogueSave saved = null)
        {
            m_seed = saved?.Seed ?? Guid.NewGuid().ToString("N");
            Stage = saved?.Stage ?? RevealStage.Recovery;
            m_flags = new HashSet<string>(saved?.Flags ?? Array.Empty<string>());
            m_inbox = new HashSet<string>(saved?.Inbox ?? Array.Empty<string>());
            m_presented = new HashSet<string>(saved?.Presented ?? Array.Empty<string>());
            m_read = new HashSet<string>(saved?.Read ?? saved?.Presented ?? Array.Empty<string>());
            Notifications = saved?.Notifications ?? DialogueNotifications.All;
            m_decisions = saved == null ? new List<DialogueDecision>() : new List<DialogueDecision>(saved.Decisions);
            foreach (var decision in m_decisions)
            {
                m_processed.Add(decision.EventId);
                if (decision.LineId != null)
                    m_reserved.Add(decision.LineId);
            }
            MarkSaved();
        }

        internal DialogueSave Snapshot() => new()
        {
            Seed = m_seed, Stage = Stage, Flags = m_flags.ToArray(), Presented = m_presented.ToArray(),
            Read = m_read.ToArray(), Notifications = Notifications,
            Inbox = m_inbox.ToArray(), Decisions = new List<DialogueDecision>(m_decisions)
        };

        internal void MarkSaved()
        {
            Pending = m_decisions.Where(d => d.LineId != null && !Presented(d.LineId) && !m_inbox.Contains(d.LineId))
                .ToList().AsReadOnly();
            if (!m_dirty || m_log == null)
                return;

            var entries = new List<JournalEntry>();
            for (int i = m_decisions.Count - 1; i >= 0; i--)
            {
                var decision = m_decisions[i];
                if (decision.Copy != null)
                    entries.Add(new JournalEntry(decision, m_log.Find(decision.EventId),
                        m_selector?.Portrait(decision.Copy.SpeakerId), !m_read.Contains(decision.LineId)));
            }
            Entries = entries.AsReadOnly();
            UnreadCount = entries.Count(e => e.Unread);
            m_dirty = false;
        }

        // Includes completions without an eligible line. Even a silent demolition supersedes a build.
        internal void PrepareJournal(DialogueSelector selector, NarrativeEventLog log, IReadOnlyList<NarrativeEvent> events)
        {
            m_log = log;
            if (selector != m_selector)
            {
                m_selector = selector;
                m_indexedDecisions = 0;
                m_dirty = true;
            }
            if (m_indexedEvents == events.Count && m_indexedDecisions == m_decisions.Count)
                return;

            for (; m_indexedEvents < events.Count; m_indexedEvents++)
            {
                var entry = events[m_indexedEvents];
                if (entry.Kind != NarrativeEventKind.HeadquartersIntroduced)
                    m_latestByPlot[entry.PlotId] = entry.EventId;
            }
            for (; m_indexedDecisions < m_decisions.Count; m_indexedDecisions++)
            {
                var decision = m_decisions[m_indexedDecisions];
                if (decision.LineId == null)
                    continue;
                if (decision.Copy == null && selector?.Capture(decision, log.Find(decision.EventId)) is { } copy)
                    m_decisions[m_indexedDecisions] = new DialogueDecision(decision.EventId, decision.Result,
                        decision.LineId, decision.ContentVersion, copy);
                m_dirty = true;
            }
            ApplyPolicy();
        }

        internal bool SetNotifications(DialogueNotifications value)
        {
            if (value == Notifications || !System.Enum.IsDefined(typeof(DialogueNotifications), value))
                return false;
            Notifications = value;
            ApplyPolicy();
            return true;
        }

        private void ApplyPolicy()
        {
            foreach (var decision in m_decisions)
            {
                string id = decision.LineId;
                if (id == null || !IsCurrent(id) && (Presented(id) || m_inbox.Contains(id)))
                    continue;

                var entry = m_log?.Find(decision.EventId);
                bool stale = entry != null && entry.Kind != NarrativeEventKind.HeadquartersIntroduced &&
                             m_latestByPlot.TryGetValue(entry.PlotId, out var latest) && latest != entry.EventId;
                if (!stale && (Notifications == DialogueNotifications.All ||
                    Notifications == DialogueNotifications.StoryOnly && decision.Copy?.Story == true))
                    continue;
                if (!Presented(id))
                    Archive(id);
                if (IsCurrent(id))
                    m_showing = null;
            }
        }

        internal bool Read(string id)
        {
            if (m_read.Contains(id) || !Entries.Any(e => e.Id == id))
                return false;

            // Only opening the full, original approved line can count as its first presentation.
            var decision = m_decisions.First(d => d.LineId == id);
            var copy = m_selector?.Capture(decision, m_log.Find(decision.EventId));
            if (!Presented(id) && copy != null && copy.SpeakerId == decision.Copy.SpeakerId &&
                copy.Text == decision.Copy.Text && m_selector.TryGetLine(id, out var line))
                Present(line);
            if (!Presented(id))
                Archive(id);
            if (IsCurrent(id))
                m_showing = null;
            m_read.Add(id);
            m_dirty = true;
            return true;
        }

        internal void Resolve(DialogueSelector selector, IReadOnlyList<NarrativeEvent> events)
        {
            if (selector == null)
                return;

            // Story clues have their own trigger and never compete with random lines.
            foreach (var clue in selector.EligibleClues(this))
                Record(new DialogueDecision(DialogueDecision.CluePrefix + clue.Id, DialogueResult.Reserved,
                    clue.Id, NarrativeCatalog.CurrentContentVersion));

            for (; m_nextEvent < events.Count; m_nextEvent++)
            {
                var entry = events[m_nextEvent];
                if (!m_processed.Contains(entry.EventId))
                    Record(selector.Select(entry, this, m_seed));
            }
        }

        private void Record(DialogueDecision decision)
        {
            m_processed.Add(decision.EventId);
            m_decisions.Add(decision);
            if (decision.LineId != null)
                m_reserved.Add(decision.LineId);
        }

        internal bool AdvanceStory(DialogueSelector selector, RevealStage stage, string[] flags)
        {
            if (selector == null || !System.Enum.IsDefined(typeof(RevealStage), stage) || stage < Stage ||
                flags == null || !flags.All(selector.IsExternalFlag))
                return false;

            int prior = m_flags.Count;
            m_flags.UnionWith(flags);
            bool changed = Stage != stage || prior != m_flags.Count;
            Stage = stage;
            return changed;
        }

        // An interrupted reveal remains unread in the inbox. Only this session can acknowledge it.
        internal bool BeginPresentation(string lineId)
        {
            if (!Pending.Any(d => d.LineId == lineId && d.ContentVersion == NarrativeCatalog.CurrentContentVersion) ||
                !m_inbox.Add(lineId))
                return false;

            m_showing = lineId;
            return true;
        }

        internal void CancelFailedWrite(string lineId)
        {
            m_inbox.Remove(lineId);
            m_showing = null;
        }

        internal bool Archive(string lineId) => m_inbox.Add(lineId);

        internal bool ConfirmPresentation(DialogueSelector selector, string lineId)
        {
            if (selector == null || !IsCurrent(lineId) || Presented(lineId) ||
                !selector.TryGetLine(lineId, out var line))
                return false;

            Present(line);
            return true;
        }

        private void Present(DialogueLine line)
        {
            m_presented.Add(line.Id);
            m_inbox.Remove(line.Id);
            m_flags.UnionWith(line.GrantedFlags);
        }
    }
}
