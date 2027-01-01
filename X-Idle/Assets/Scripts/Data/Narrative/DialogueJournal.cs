using System.Collections.Generic;
using Data.Enum;
using Newtonsoft.Json;
using UnityEngine;

namespace Data.Narrative
{
    public interface IDialogueJournal
    {
        IReadOnlyList<JournalEntry> Entries { get; }
        bool RestorationArchiveUnlocked { get; }
        int UnreadCount { get; }
        void Read(string lineId);
    }

    public sealed class JournalEntry
    {
        public string Id { get; }
        public string Milestone => RestorationStory.ObjectiveId(Id);
        public string SpeakerId { get; }
        public string Speaker { get; }
        public string Role { get; }
        public Sprite Portrait { get; }
        public string Text { get; }
        public bool Unread { get; }
        internal bool KeepAfterReading { get; }
        public bool HasCurrentSource { get; }
        public DistrictName? District { get; }
        public BuildingType? Building { get; }
        public int Level { get; }
        public NarrativeEventKind? Kind { get; }

        internal JournalEntry(DialogueDecision decision, NarrativeEvent source, DialogueSelector selector, bool unread)
        {
            Id = decision.LineId;
            SpeakerId = decision.Copy.SpeakerId;
            Speaker = decision.Copy.Speaker;
            Role = decision.Copy.Role;
            Text = decision.Copy.Text;
            Portrait = selector?.Portrait(SpeakerId);
            var line = selector?.CurrentLine(decision, source);
            HasCurrentSource = line != null;
            // Clues and restoration chapters share a story event id, even in older saves.
            KeepAfterReading = decision.EventId == DialogueDecision.CluePrefix + Id ||
                source?.Kind == NarrativeEventKind.HeadquartersIntroduced || line?.GrantedFlags is { Length: > 0 };
            Unread = unread;
            District = source?.District;
            Building = source?.Type;
            Level = source?.TargetLevel ?? 0;
            Kind = source?.Kind;
        }
    }

    // Keep the exact approved copy even if a later content pack retires the line.
    [JsonObject(ItemRequired = Required.Always)]
    internal sealed class JournalText
    {
        public string SpeakerId { get; }
        public string Speaker { get; }
        public string Role { get; }
        public string Text { get; }

        [JsonConstructor]
        internal JournalText(string speakerId, string speaker, string role, string text)
        {
            SpeakerId = speakerId;
            Speaker = speaker;
            Role = role;
            Text = text;
        }

        internal bool IsValid => !string.IsNullOrWhiteSpace(SpeakerId) && !string.IsNullOrWhiteSpace(Speaker) &&
            !string.IsNullOrWhiteSpace(Role) && !string.IsNullOrWhiteSpace(Text);
    }
}
