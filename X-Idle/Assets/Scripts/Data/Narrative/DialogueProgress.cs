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

        [JsonConstructor]
        internal DialogueDecision(string eventId, DialogueResult result, string lineId, int contentVersion)
        {
            EventId = eventId;
            Result = result;
            LineId = lineId;
            ContentVersion = contentVersion;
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
                    if (string.IsNullOrWhiteSpace(decision.LineId) || !reserved.Add(decision.LineId))
                        return false;
                    if (decision.EventId == DialogueDecision.CluePrefix + decision.LineId)
                        continue;
                }
                else if (decision.LineId != null)
                    return false;

                if (!versions.TryGetValue(decision.EventId, out int revision) || revision != decision.ContentVersion)
                    return false;
            }
            return Presented.All(reserved.Remove) &&
                   (schemaVersion < 5 || Unique(Inbox) && Inbox.All(reserved.Contains));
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
            Inbox = m_inbox.ToArray(), Decisions = new List<DialogueDecision>(m_decisions)
        };

        internal void MarkSaved() => Pending = m_decisions
            .Where(d => d.LineId != null && !Presented(d.LineId) && !m_inbox.Contains(d.LineId)).ToList().AsReadOnly();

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
            if (selector == null || lineId == null || m_showing != lineId ||
                !selector.TryGetLine(lineId, out var line) || !m_presented.Add(lineId))
                return false;

            m_showing = null;
            m_inbox.Remove(lineId);
            m_flags.UnionWith(line.GrantedFlags);
            return true;
        }
    }
}
