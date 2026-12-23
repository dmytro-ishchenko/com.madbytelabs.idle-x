namespace Data.Persistent
{
    /// <summary>Optional city onboarding checkpoint. Older saves have no entry.</summary>
    public sealed class TutorialSave
    {
        public TutorialSave(string key, string[] completed, bool skipped)
        {
            Key = key;
            m_completed = completed == null ? System.Array.Empty<string>() : (string[])completed.Clone();
            Skipped = skipped;
        }

        public string Key { get; }
        private readonly string[] m_completed;
        public string[] Completed => (string[])m_completed.Clone();
        public bool Skipped { get; }
    }
}
