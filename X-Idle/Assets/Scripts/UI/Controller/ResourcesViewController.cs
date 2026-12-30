using MadByteLabs.Localization;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using Data.Model;
using UnityEngine;
using TMPro;
using UI.Event;
using UnityEngine.UI;

namespace UI.Controller
{
    internal class ResourcesViewController : MonoNode
    {
        [SerializeField] private TMP_Text m_skrapLabel;
        [SerializeField] private TMP_Text m_energyLabel;
        [SerializeField] private TMP_Text m_foodLabel;
        [SerializeField] private TMP_Text m_waterLabel;
        [SerializeField] private TMP_Text m_dataLabel;
        [SerializeField] private TMP_Text m_partsLabel;

        [SerializeField] private Button m_skrapButton;
        [SerializeField] private Button m_energyButton;
        [SerializeField] private Button m_foodButton;
        [SerializeField] private Button m_waterButton;
        [SerializeField] private Button m_dataButton;
        [SerializeField] private Button m_partsButton;

        internal Transform ScrapTarget => m_skrapButton.transform;

        private void Awake()
        {
            m_skrapButton.onClick.AddWithSound(() =>
            {
                Node.TriggerEvent(new OpenResourcesInfoEventArgs(GameResourceType.Scrap));
            });
            m_energyButton.onClick.AddWithSound(() =>
            {
                Node.TriggerEvent(new OpenResourcesInfoEventArgs(GameResourceType.Energy));
            });
            m_foodButton.onClick.AddWithSound(() =>
            {
                Node.TriggerEvent(new OpenResourcesInfoEventArgs(GameResourceType.Food));
            });
            m_waterButton.onClick.AddWithSound(() =>
            {
                Node.TriggerEvent(new OpenResourcesInfoEventArgs(GameResourceType.Water));
            });
            m_dataButton.onClick.AddWithSound(() =>
            {
                Node.TriggerEvent(new OpenResourcesInfoEventArgs(GameResourceType.Data));
            });
            m_partsButton.onClick.AddWithSound(() =>
            {
                Node.TriggerEvent(new OpenResourcesInfoEventArgs(GameResourceType.Parts));
            });
        }

        private UserResources m_resources;

        private void OnEnable()
        {
            Loc.LanguageChanged += RefreshAmounts;
            RefreshAmounts();
        }

        private void OnDisable() => Loc.LanguageChanged -= RefreshAmounts;

        private void RefreshAmounts()
        {
            if (m_resources != null) UpdateUserResources(m_resources);
        }

        public void UpdateUserResources(UserResources userResources)
        {
            m_resources = userResources;
            m_skrapLabel.text = UiFormat.Compact(userResources.GetGameResourceValue(GameResourceType.Scrap));
            m_energyLabel.text = UiFormat.Compact(userResources.GetGameResourceValue(GameResourceType.Energy));
            m_foodLabel.text = UiFormat.Compact(userResources.GetGameResourceValue(GameResourceType.Food));
            m_waterLabel.text = UiFormat.Compact(userResources.GetGameResourceValue(GameResourceType.Water));
            m_partsLabel.text = UiFormat.Compact(userResources.GetGameResourceValue(GameResourceType.Parts));
            m_dataLabel.text = UiFormat.Compact(userResources.GetGameResourceValue(GameResourceType.Data));
        }
    }
}
