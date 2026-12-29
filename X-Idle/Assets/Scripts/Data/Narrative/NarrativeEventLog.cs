using System.Collections.Generic;

namespace Data.Narrative
{
    // One in-memory log per city. Recording does not publish UI callbacks or consume dialogue.
    internal sealed class NarrativeEventLog
    {
        private readonly HashSet<string> m_recorded = new();
        private readonly List<NarrativeEvent> m_entries = new();

        internal NarrativeEventLog() => Entries = m_entries.AsReadOnly();

        internal IReadOnlyList<NarrativeEvent> Entries { get; }

        internal bool TryRecord(NarrativeEvent entry)
        {
            if (!m_recorded.Add(entry.EventId))
                return false;
            m_entries.Add(entry);
            return true;
        }
    }
}
