using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using Sound;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI.Enum;
using UI.Event;
using UI.Event.Context;

namespace UI.Popup.Settings
{
    internal class SettingsPopup : BasePopup
    {
        [SerializeField] private SoundElement m_soundEffect;
        [SerializeField] private SoundElement m_soundMusic;
        [SerializeField] private Button m_resetButton;

        protected new void Awake()
        {
            m_resetButton.onClick.AddWithSound(() =>
            {
                Node.TriggerEvent(new ShowPopupEventArgs(new ShowEmptyContext(PopupType.ConfirmResetProgress)));
            });
            if (Config.GameLocalizationSettings.Enabled)
                CreateLanguageRow();
            base.Awake();
        }

        private void OnEnable()
        {
            if (m_language)
            {
                Loc.LanguageChanged += RefreshLanguage;
                RefreshLanguage();
            }
            m_soundEffect.VolumeSlider.value = SoundSystem.Instance.EffectVolume;
            m_soundEffect.SoundValueLabel.text = UiFormat.Percent((int)(m_soundEffect.VolumeSlider.value * 100));
            m_soundMusic.VolumeSlider.value = SoundSystem.Instance.AmbientVolume;
            m_soundMusic.SoundValueLabel.text = UiFormat.Percent((int)(m_soundMusic.VolumeSlider.value * 100));

            m_soundEffect.VolumeSlider.onValueChanged.AddListener((volume) =>
            {
                SoundSystem.Instance.SetEffectVolume(volume);
                m_soundEffect.SoundValueLabel.text = UiFormat.Percent((int)(volume * 100));
            });
            m_soundMusic.VolumeSlider.onValueChanged.AddListener((volume) =>
            {
                SoundSystem.Instance.SetAmbientVolume(volume);
                m_soundMusic.SoundValueLabel.text = UiFormat.Percent((int)(volume * 100));
            });
        }

        private void OnDisable()
        {
            if (m_language)
                Loc.LanguageChanged -= RefreshLanguage;
            m_soundEffect.VolumeSlider.onValueChanged.RemoveAllListeners();
            m_soundMusic.VolumeSlider.onValueChanged.RemoveAllListeners();
        }

        private TMP_Text m_language;
        private Button m_english, m_ukrainian;
        private bool m_switching;

        private void CreateLanguageRow()
        {
            var row = Controller.DialogueWidgets.Node(m_resetButton.transform.parent, "Language", 0, 0, 0, 106);
            row.SetSiblingIndex(m_resetButton.transform.GetSiblingIndex());
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 106;
            var art = Config.UIConfig.Instance.TutorialArtwork;
            m_language = Controller.DialogueWidgets.Label(row, "Caption", art.Body, 0, 0, 0, 106, 52, Controller.WorkDisplay.Cream);
            var caption = m_language.rectTransform;
            caption.anchorMax = new Vector2(.33f, 1);
            caption.offsetMin = new Vector2(12, 0);
            caption.offsetMax = Vector2.zero;

            m_english = Option("en", K.Settings.English, .34f, .65f);
            m_ukrainian = Option("uk", K.Settings.Ukrainian, .66f, 1);

            Button Option(string code, string key, float left, float right)
            {
                var image = Controller.DialogueWidgets.Graphic(row, code, art.Rows, 0, 0, 0, 0);
                image.type = Image.Type.Sliced;
                image.rectTransform.anchorMin = new Vector2(left, 0);
                image.rectTransform.anchorMax = new Vector2(right, 1);
                var label = Controller.DialogueWidgets.Label(image.transform, "Label", art.Number, 0, 0, 0, 0, 46, Controller.WorkDisplay.Cream);
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(10, 0);
                label.rectTransform.offsetMax = new Vector2(-10, 0);
                label.alignment = TextAlignmentOptions.Midline;
                label.text = Loc.Get(key);
                var button = Clickable(image);
                button.transition = Selectable.Transition.None;
                button.onClick.AddWithSound(() => SelectLanguage(code));
                return button;
            }
        }

        private async void SelectLanguage(string code)
        {
            if (m_switching || Loc.CurrentLanguage == code) return;
            m_switching = true;
            RefreshLanguage();
            try { await Loc.SetLanguageAsync(code); }
            catch (Exception error) { Debug.LogException(error); }
            finally
            {
                m_switching = false;
                if (this) RefreshLanguage();
            }
        }

        private void RefreshLanguage()
        {
            m_language.text = Loc.Get(K.Settings.Language);
            var art = Config.UIConfig.Instance.TutorialArtwork;
            UpdateOption(m_english, Loc.CurrentLanguage == "en");
            UpdateOption(m_ukrainian, Loc.CurrentLanguage == "uk");

            void UpdateOption(Button button, bool selected)
            {
                button.interactable = !selected && !m_switching;
                button.image.sprite = selected ? art.Amber : art.Rows;
                button.GetComponentInChildren<TMP_Text>().color = selected ? Controller.WorkDisplay.Gold : Controller.WorkDisplay.Cream;
            }
        }

        [Serializable]
        class SoundElement
        {
            public Slider VolumeSlider;
            public TMP_Text SoundValueLabel;
        }
    }
}
