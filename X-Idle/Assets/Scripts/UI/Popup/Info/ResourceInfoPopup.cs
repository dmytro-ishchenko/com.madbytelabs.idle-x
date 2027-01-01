using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using UnityEngine;
using TMPro;
using UI.Event.Context;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal class ResourceInfoPopup : BasePopup
    {
        [SerializeField] private TMP_Text m_resourceName;
        [SerializeField] private Image m_resourceIcon;
        [SerializeField] private TMP_Text m_resourceDescription;
        [SerializeField] private TMP_Text m_buildingNameName;
        [SerializeField] private Image m_buildingIcon;
        [SerializeField] private TMP_Text m_productionLabel;
        [SerializeField] private TMP_Text m_useLabel;
        [SerializeField] private TMP_Text m_capacityLabel;
        [SerializeField] private GameObject m_usageBlock;

        internal void FitMetrics()
        {
            FitMetric(m_productionLabel);
            FitMetric(m_capacityLabel);
            if (m_usageBlock.activeSelf) FitMetric(m_useLabel);
        }

        private static void FitMetric(TMP_Text value)
        {
            foreach (Transform child in value.transform.parent)
                if (child.TryGetComponent<TMP_Text>(out var caption) && caption != value)
                    InfoElement.FitRow(caption, value);
        }

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is ShowResourceInfoContext showContext)
            {
                var model = showContext.ResourceInfoContext;
                m_resourceName.text = UiNames.Resource(model.ResourceType).ToUpperInvariant();
                m_resourceIcon.sprite = PopupSprite(model.ResourceIcon);
                m_resourceDescription.text = UiNames.ResourceDescription(model.ResourceType);

                m_buildingNameName.text = UiNames.Building(model.Producer);
                m_buildingIcon.sprite = PopupSprite(model.ProductionBuildingIcon);

                m_productionLabel.text = Loc.Get(K.Common.PerMinute, UiFormat.Compact(model.CurrentProduction));
                if (model.CurrentUse == 0)
                {
                    m_usageBlock.SetActive(false);
                }
                else
                {
                    m_usageBlock.SetActive(true);
                    m_useLabel.text = Loc.Get(K.Common.PerMinute, UiFormat.Compact(model.CurrentUse));
                }

                m_capacityLabel.text =
                    UiFormat.Progress(UiFormat.Compact(model.CurrentAmount), UiFormat.Compact(model.StorageCapacity));

                UiTypography.Paragraph(m_resourceDescription);
                m_resourceDescription.GetComponent<LayoutElement>().preferredHeight = -1;
                FitMetrics();
                base.Show(context, complete);
            }
        }
    }
}
