using System;
using UnityEngine;

namespace Data.Narrative
{
    public abstract class NarrativeCatalog : ScriptableObject
    {
        public const int CurrentSchema = 1;
        public const int CurrentContentVersion = 1;

        public int SchemaVersion = CurrentSchema;
        public int ContentVersion = CurrentContentVersion;
        // Reserve previously published IDs even after their records leave the active catalog.
        public string[] RetiredIds = Array.Empty<string>();
    }

    public enum Approval { Draft, InReview, Approved, Published }
    public enum RevealStage { Recovery, Investigation, BrokenDirective, Reinterpretation }

    [Serializable]
    public abstract class NarrativeEntry
    {
        public string Id;
        public Approval Status;
        public string SourceUrl;
    }

    [Serializable]
    public sealed class Translation
    {
        public string Locale;
        [TextArea] public string Text;
    }
}
