using Data.Enum;
using UnityEngine;

namespace Data.Narrative
{
    public interface IDialogueFeed
    {
        DialogueCard Peek(DistrictName district);
        bool Begin(string lineId);
        bool IsCurrent(string lineId);
        void Interrupt(string lineId);
        void Finish(string lineId);
        void Confirm(string lineId, DistrictName? archiveOverflow = null);
        void ArchiveRemaining(DistrictName district);
    }

    public sealed class DialogueCard
    {
        public string Id { get; }
        public string PlotId { get; }
        public Sprite Portrait { get; }
        public string SpeakerId { get; }
        public string Speaker { get; }
        public string Role { get; }
        public string Text { get; }

        internal DialogueCard(string lineId, string plotId, Sprite portrait, string speakerId,
            string speaker, string role, string text)
        {
            Id = lineId;
            PlotId = plotId;
            Portrait = portrait;
            SpeakerId = speakerId;
            Speaker = speaker;
            Role = role;
            Text = text;
        }
    }
}
