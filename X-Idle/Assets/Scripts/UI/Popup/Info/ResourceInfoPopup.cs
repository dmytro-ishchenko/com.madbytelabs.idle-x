using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using Data.Utility;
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

                m_productionLabel.text = Loc.Get(K.Common.PerMinute, DataUtility.ValueToString(model.CurrentProduction));
                if (model.CurrentUse == 0)
                {
                    m_usageBlock.SetActive(false);
                }
                else
                {
                    m_usageBlock.SetActive(true);
                    m_useLabel.text = Loc.Get(K.Common.PerMinute, DataUtility.ValueToString(model.CurrentUse));
                }

                m_capacityLabel.text =
                    $"{DataUtility.ValueToString(model.CurrentAmount)} / {DataUtility.ValueToString(model.StorageCapacity)}";

                base.Show(context, complete);
            }
        }
    }
}
