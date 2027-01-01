using NUnit.Framework;
using TMPro;
using UI.Config;
using UnityEngine;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class GameFontTests
    {
        private const string Alphabet = "АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя";
        private const string Probe = "H9" + Alphabet + "'’ʼ«»–—…№%×";

        [Test]
        public void GameFontsRenderUkrainianWithoutReplacingLatinOrDigits()
        {
            var artwork = UIConfig.Instance.TutorialArtwork;
            CheckGlyphs(artwork.Heading, artwork.Heading.fallbackFontAssetTable[0]);
            CheckGlyphs(artwork.Body, artwork.Body.fallbackFontAssetTable[0]);
            CheckGlyphs(artwork.Number, artwork.Number);
        }

#if UNITY_EDITOR
        [TestCase("TopBar")]
        [TestCase("UserInfoViewController")]
        public void AdditionalHudFontsRenderUkrainian(string prefab)
        {
            var root = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Scripts/UI/Prefabs/{prefab}.prefab");
            var label = root.GetComponentInChildren<TMP_Text>(true);
            var artwork = UIConfig.Instance.TutorialArtwork;
            CheckGlyphs(label.font, prefab == "TopBar" ? artwork.Number : artwork.Heading.fallbackFontAssetTable[0]);
        }
#endif

        private static void CheckGlyphs(TMP_FontAsset font, TMP_FontAsset ukrainian)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas));
            bool originalFeatures = font.getFontFeatures;
            bool ukrainianFeatures = ukrainian.getFontFeatures;
            try
            {
                // Glyph coverage does not require writing new kerning pairs to the project assets.
                font.getFontFeatures = false;
                ukrainian.getFontFeatures = false;
                var label = new GameObject("Probe", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                label.transform.SetParent(canvas.transform, false);
                label.rectTransform.sizeDelta = new Vector2(8192, 256);
                label.font = font;
                label.fontSize = 64;
                label.text = Probe;
                label.ForceMeshUpdate();

                Assert.That(label.textInfo.characterCount, Is.EqualTo(Probe.Length), font.name);
                for (int i = 0; i < Probe.Length; i++)
                {
                    var glyph = label.textInfo.characterInfo[i];
                    string context = $"{font.name} U+{(int)Probe[i]:X4}";
                    Assert.That(glyph.isVisible, Is.True, context);
                    Assert.That(glyph.textElement.unicode, Is.EqualTo((uint)Probe[i]), context);
                    if (i < 2)
                        Assert.That(glyph.fontAsset, Is.SameAs(font), context);
                    else if (i < Alphabet.Length + 2)
                        Assert.That(glyph.fontAsset, Is.SameAs(ukrainian), context);
                }
            }
            finally
            {
                font.getFontFeatures = originalFeatures;
                ukrainian.getFontFeatures = ukrainianFeatures;
                Object.Destroy(canvas);
            }
        }
    }
}
