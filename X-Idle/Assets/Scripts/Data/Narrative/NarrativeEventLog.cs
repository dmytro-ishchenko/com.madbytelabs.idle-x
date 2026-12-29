using System.Collections.Generic;

namespace Data.Narrative
{
    // Readers see only the last successful city checkpoint. Pending IDs also block replays.
    internal sealed class NarrativeEventLog
    {
        private readonly HashSet<string> m_recorded = new();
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
        internal bool HasIntroduction => m_recorded.Contains(NarrativeEvent.HeadquartersKey);

        internal bool TryRecord(NarrativeEvent entry)
        {
            if (!m_recorded.Add(entry.EventId))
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
