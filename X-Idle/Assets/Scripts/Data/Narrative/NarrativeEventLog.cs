using System.Collections.Generic;

namespace Data.Narrative
{
    // Readers see only the last successful city checkpoint. Pending IDs also block replays.
    internal sealed class NarrativeEventLog
    {
        private readonly Dictionary<string, NarrativeEvent> m_recorded = new();
        private readonly List<NarrativeEvent> m_committed = new();
        private readonly List<NarrativeEvent> m_pending = new();

        internal NarrativeEventLog(IEnumerable<NarrativeEvent> saved = null)
        {
            Entries = m_committed.AsReadOnly();
            if (saved == null)
                return;

            foreach (var entry in saved)
                TryRecord(entry);
            MarkSaved();
        }

        internal IReadOnlyList<NarrativeEvent> Entries { get; }
        internal bool HasIntroduction => m_recorded.ContainsKey(NarrativeEvent.HeadquartersKey);
        internal NarrativeEvent Find(string eventId) => m_recorded.GetValueOrDefault(eventId);

        internal bool TryRecord(NarrativeEvent entry)
        {
            if (!m_recorded.TryAdd(entry.EventId, entry))
                return false;
            m_pending.Add(entry);
            return true;
        }

        internal List<NarrativeEvent> Snapshot()
        {
            var snapshot = new List<NarrativeEvent>(m_committed.Count + m_pending.Count);
            snapshot.AddRange(m_committed);
            snapshot.AddRange(m_pending);
            return snapshot;
        }

        internal void MarkSaved()
        {
            m_committed.AddRange(m_pending);
            m_pending.Clear();
        }
    }
}
