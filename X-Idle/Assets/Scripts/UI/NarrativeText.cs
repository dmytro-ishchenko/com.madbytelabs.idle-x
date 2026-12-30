using MadByteLabs.Localization;

namespace UI
{
    // Older journal entries and isolated previews can outlive their localization keys.
    internal static class NarrativeText
    {
        internal static string Name(string speakerId, string source) =>
            Resolve("Characters." + speakerId + ".name", source);

        internal static string Role(string speakerId, string source) =>
            Resolve("Characters." + speakerId + ".role", source);

        internal static string Line(string lineId, string source) =>
            Resolve("Dialogue." + lineId, source);

        private static string Resolve(string key, string source) =>
            Loc.HasKey(key) ? Loc.Get(key) : source;
    }
}
