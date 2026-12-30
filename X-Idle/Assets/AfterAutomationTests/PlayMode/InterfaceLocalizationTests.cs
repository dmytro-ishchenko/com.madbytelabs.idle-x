#if UNITY_EDITOR
using System.Linq;
using System.Threading.Tasks;
using Data.Enum;
using MadByteLabs.Localization;
using NUnit.Framework;
using TMPro;
using UI;
using UI.Config;
using UI.Popup.Settings;
using Unity.Localization;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class InterfaceLocalizationTests
    {
        private const string Preference = "MadByteLabs.Localization.Language";

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void EditorAndBuildLanguageOptionsAreIndependent(bool editor, bool build)
        {
            var config = ScriptableObject.CreateInstance<GameLocalizationSettings>();
            try
            {
                using var data = new SerializedObject(config);
                data.FindProperty("m_enableInEditor").boolValue = editor;
                data.FindProperty("m_enableInBuild").boolValue = build;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(config.EnabledFor(true), Is.EqualTo(editor));
                Assert.That(config.EnabledFor(false), Is.EqualTo(build));
            }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public async Task SettingsRespectTheConfiguredLanguageMode()
        {
            await Loc.InitializeAsync();
            var original = LocalizationSettings.SelectedLocale;
            var saved = PlayerPrefs.HasKey(Preference) ? PlayerPrefs.GetString(Preference) : null;
            var artwork = UI.Config.UIConfig.Instance.TutorialArtwork;
            var fonts = new[] { artwork.Heading, artwork.Body, artwork.Number }
                .SelectMany(font => font.fallbackFontAssetTable.Append(font)).Where(font => font).Distinct()
                .ToDictionary(font => font, font => font.getFontFeatures);
            var root = new GameObject("Test UI", typeof(Canvas));
            try
            {
                foreach (var font in fonts.Keys) font.getFontFeatures = false;
                var config = Resources.Load<GameLocalizationSettings>(nameof(GameLocalizationSettings));
                Assert.That(config, Is.Not.Null);
                Assert.That(GameLocalizationSettings.Enabled, Is.EqualTo(config.EnabledFor(true)));
                if (GameLocalizationSettings.Enabled)
                    await Loc.SetLanguageAsync("en");
                else
                    Assert.That(Loc.CurrentLanguage, Is.EqualTo("en"));
                var viewport = new GameObject("Viewport", typeof(RectTransform)).GetComponent<RectTransform>();
                viewport.SetParent(root.transform, false);
                viewport.sizeDelta = new Vector2(1080, 1920);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Scripts/UI/Prefabs/Settings.prefab");
                var popup = Object.Instantiate(prefab, viewport).GetComponent<SettingsPopup>();
                popup.gameObject.SetActive(true);
                var labels = popup.GetComponentsInChildren<LocalizedText>(true);
                Assert.That(labels.Length, Is.EqualTo(4));
                var row = popup.Panel.Find("Language");
                if (!GameLocalizationSettings.Enabled)
                {
                    Assert.That(row, Is.Null);
                    PlayerPrefs.SetString(Preference, "uk");
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale("uk");
                    Assert.That(Loc.CurrentLanguage, Is.EqualTo("en"));
                    await Loc.SetLanguageAsync("uk");
                    Assert.That(Loc.CurrentLanguage, Is.EqualTo("en"));
                    await Loc.SetLanguageAsync("en");
                    Assert.That(PlayerPrefs.GetString(Preference), Is.EqualTo("uk"));
                    Assert.That(Loc.CurrentLanguage, Is.EqualTo("en"));
                    Assert.That(Loc.Get(LocKeys.Settings.Title), Is.EqualTo("SETTINGS"));
                    popup.gameObject.SetActive(false);
                    popup.gameObject.SetActive(true);
                    await Task.Yield();
                    Assert.That(popup.Panel.Find("Language"), Is.Null);
                    foreach (var label in labels)
                        Assert.That(label.GetComponent<TMP_Text>().text, Is.EqualTo(Loc.Get(label.Key)));
                    return;
                }

                Assert.That(row, Is.Not.Null);
                var en = row.Find("en").GetComponent<Button>();
                var uk = row.Find("uk").GetComponent<Button>();
                foreach (var code in new[] { "uk", "en" })
                {
                    var option = code == "en" ? en : uk;
                    Assert.That(option.interactable, Is.True);
                    option.onClick.Invoke();
                    await Task.Yield();
                    Canvas.ForceUpdateCanvases();
                    Assert.That(Loc.CurrentLanguage, Is.EqualTo(code));
                    Assert.That(PlayerPrefs.GetString(Preference), Is.EqualTo(code));
                    Assert.That(option.interactable, Is.False);
                    Assert.That(row.Find("Caption").GetComponent<TMP_Text>().text,
                        Is.EqualTo(code == "en" ? "Language" : "Мова"));
                    foreach (var label in labels)
                        Assert.That(label.GetComponent<TMP_Text>().text, Is.EqualTo(Loc.Get(label.Key)));
                    Assert.That(UiNames.District(DistrictName.CityCore), Is.EqualTo(code == "en" ? "City Core" : "Центр міста"));
                    Assert.That(UiNames.Resource(GameResourceType.Water), Is.EqualTo(code == "en" ? "Water" : "Вода"));
                    Assert.That(UiNames.Building(BuildingType.Warehouse), Is.EqualTo(code == "en" ? "Warehouse" : "Склад"));
                    Assert.That(UiNames.Objective("5"), Is.EqualTo(code == "en" ? "Communication Network" : "Мережа зв’язку"));
                    Assert.That(Loc.Get(LocKeys.Common.PerMinute, 12), Is.EqualTo(code == "en" ? "12 / min" : "12 / хв"));
                    foreach (var label in row.GetComponentsInChildren<TMP_Text>())
                    {
                        label.ForceMeshUpdate();
                        Assert.That(label.isTextOverflowing, Is.False, label.text);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                foreach (var pair in fonts) pair.Key.getFontFeatures = pair.Value;
                LocalizationSettings.SelectedLocale = original;
                if (saved == null) PlayerPrefs.DeleteKey(Preference);
                else PlayerPrefs.SetString(Preference, saved);
            }
        }

        [TestCase("en", "WORK QUEUE", "No active work", "No orders waiting")]
        [TestCase("uk", "ЧЕРГА РОБІТ", "Немає активних робіт", "Черга порожня")]
        public async Task QueueVariantOverridesResourceBalanceLabels(string code, string title, string idle, string empty)
        {
            await Loc.InitializeAsync();
            var original = LocalizationSettings.SelectedLocale;
            try
            {
                LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                var root = UI.Config.UIConfig.Instance.WorkQueue.transform;
                const string content = "Panel/Scroll View/Viewport/Content/";
                LocalizedText Binding(string path) => root.Find(path).GetComponent<LocalizedText>();

                Assert.That(Loc.Get(Binding("Panel/Title").Key), Is.EqualTo(title));
                Assert.That(Loc.Get(Binding(content + "Production/Empty/Message").Key), Is.EqualTo(idle));
                Assert.That(Loc.Get(Binding(content + "Consumption/Empty/Message").Key), Is.EqualTo(empty));

                // The controller supplies counts and context-sensitive instructions when the queue opens.
                Assert.That(Binding("Panel/Caption"), Is.Null);
                Assert.That(Binding(content + "PRODUCTION Header/Title"), Is.Null);
                Assert.That(Binding(content + "CONSUMPTION Header/Title"), Is.Null);
            }
            finally { LocalizationSettings.SelectedLocale = original; }
        }

        [Test]
        public async Task EveryPopupBindingHasATranslationInBothLanguages()
        {
            await Loc.InitializeAsync();
            var original = LocalizationSettings.SelectedLocale;
            try
            {
                var labels = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Scripts/UI/Prefabs" })
                    .Select(id => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id)))
                    .SelectMany(root => root.GetComponentsInChildren<LocalizedText>(true)).ToArray();
                Assert.That(labels.Length, Is.GreaterThanOrEqualTo(79));
                foreach (var code in new[] { "en", "uk" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(code);
                    foreach (var label in labels)
                    {
                        Assert.That(label.Key, Is.Not.Null.And.Not.Empty, label.name);
                        Assert.That(Loc.Get(label.Key), Is.Not.Empty.And.Not.EqualTo(label.Key), label.Key);
                    }
                }
            }
            finally { LocalizationSettings.SelectedLocale = original; }
        }
    }
}
#endif
