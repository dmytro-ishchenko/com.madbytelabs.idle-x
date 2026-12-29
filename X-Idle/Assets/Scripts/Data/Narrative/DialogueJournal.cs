using System.Collections.Generic;
using Data.Enum;
using Newtonsoft.Json;
using UnityEngine;

namespace Data.Narrative
{
    public enum DialogueNotifications { All, StoryOnly, Off }

    public interface IDialogueJournal
    {
        IReadOnlyList<JournalEntry> Entries { get; }
        int UnreadCount { get; }
        DialogueNotifications Notifications { get; }
        void SetNotifications(DialogueNotifications value);
        void Read(string lineId);
    }

    public sealed class JournalEntry
    {
        public string Id { get; }
        public string SpeakerId { get; }
        public string Speaker { get; }
        public string Role { get; }
        public Sprite Portrait { get; }
        public string Text { get; }
        public bool Unread { get; }
        public DistrictName? District { get; }
        public BuildingType? Building { get; }
        public int Level { get; }
        public NarrativeEventKind? Kind { get; }

        internal JournalEntry(DialogueDecision decision, NarrativeEvent source, Sprite portrait, bool unread)
        {
            Id = decision.LineId;
            SpeakerId = decision.Copy.SpeakerId;
            Speaker = decision.Copy.Speaker;
            Role = decision.Copy.Role;
            Text = decision.Copy.Text;
            Portrait = portrait;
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
        public bool Story { get; }

        [JsonConstructor]
        internal JournalText(string speakerId, string speaker, string role, string text, bool story)
        {
            SpeakerId = speakerId;
            Speaker = speaker;
            Role = role;
            Text = text;
            Story = story;
        }

        internal bool IsValid => !string.IsNullOrWhiteSpace(SpeakerId) && !string.IsNullOrWhiteSpace(Speaker) &&
            !string.IsNullOrWhiteSpace(Role) && !string.IsNullOrWhiteSpace(Text);
    }
}
