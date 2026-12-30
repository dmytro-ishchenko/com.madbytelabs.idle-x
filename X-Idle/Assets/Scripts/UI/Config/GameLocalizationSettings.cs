using MadByteLabs.Localization;
using Unity.Localization;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UI.Config
{
    internal sealed class GameLocalizationSettings : ScriptableObject
    {
        private const string ResourceName = nameof(GameLocalizationSettings);

        [SerializeField, Tooltip("Allow language selection in the Unity Editor during Play Mode.")]
        private bool m_enableInEditor = true;

        [SerializeField, Tooltip("Allow language selection in player builds, including development builds.")]
        private bool m_enableInBuild = true;

        internal bool EnabledFor(bool editor) => editor ? m_enableInEditor : m_enableInBuild;
        internal static bool Enabled { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Configure()
        {
            // Re-entering Play Mode can retain event handlers when domain reload is disabled.
            LocalizationSettings.SelectedLocaleChanged -= KeepProjectLocale;
            var settings = Resources.Load<GameLocalizationSettings>(ResourceName);
            Enabled = settings && settings.EnabledFor(Application.isEditor);
            if (Enabled)
                return;

            LocalizationSettings.SelectedLocaleChanged += KeepProjectLocale;
            // Install the store before any scene can access Loc. Bootstrap awaits this same task.
            _ = Loc.InitializeAsync(new ProjectLanguageStore());
        }

        private static void KeepProjectLocale(Locale locale)
        {
            if (!Application.isPlaying)
                return;

            var project = LocalizationSettings.Instance.ProjectLocale;
            if (locale != project)
                LocalizationSettings.SelectedLocale = project;
        }

        private sealed class ProjectLanguageStore : ILanguageStore
        {
            public string Load() => LocalizationSettings.Instance.ProjectLocale.Code;

            // A single-language release must preserve the player's previous preference.
            public void Save(string code) { }
        }

#if UNITY_EDITOR
        [SettingsProvider]
        private static SettingsProvider CreateProvider() => new("Project/AFTER/Localization", SettingsScope.Project)
        {
            guiHandler = _ =>
            {
                var settings = Resources.Load<GameLocalizationSettings>(ResourceName);
                if (!settings)
                {
                    EditorGUILayout.HelpBox("Missing GameLocalizationSettings in Resources.", MessageType.Error);
                    return;
                }

                using var data = new SerializedObject(settings);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    EditorGUILayout.PropertyField(data.FindProperty(nameof(m_enableInEditor)));
                    EditorGUILayout.PropertyField(data.FindProperty(nameof(m_enableInBuild)));
                    if (data.ApplyModifiedProperties())
                        AssetDatabase.SaveAssetIfDirty(settings);
                }
                EditorGUILayout.HelpBox("When disabled, the game uses the project language (English) and hides " +
                    "the language selector. Translation files and saved preferences are kept. Changes apply on " +
                    "the next Play session or build.", MessageType.Info);
            }
        };
#endif
    }
}
