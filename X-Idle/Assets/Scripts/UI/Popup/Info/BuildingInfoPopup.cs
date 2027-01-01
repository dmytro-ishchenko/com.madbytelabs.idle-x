using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using Data.Enum;
using System;
using System.Collections.Generic;
using Data.Model.Popup;
using TMPro;
using Data;
using Data.Model;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal class BuildingInfoPopup : BuildingDetailPopup
    {
        [SerializeField] private TMP_Text m_name;
        [SerializeField] private TMP_Text m_description;
        [SerializeField] private Image m_icon;
        [SerializeField] private Image m_producedResource;
        [SerializeField] private TMP_Text m_conditionValue;
        [SerializeField] private TMP_Text m_level;
        [SerializeField] private InfoElement m_infoElement;
        [SerializeField] private InfoElement m_capacityElement;
        [SerializeField] private Transform m_effectRoot;
        [SerializeField] private GameObject m_storageBlock;
        [SerializeField] private Transform m_storageRoot;
        [SerializeField] private GameObject m_conditionBlock;
        [SerializeField] private InfoElement m_efficiencyElement;
        [SerializeField] private Button[] m_buttons;
        [SerializeField] private Color m_positiveColor;
        [SerializeField] private Color m_negativeColor;
        [SerializeField] private Color m_capacityColor;
        private readonly List<InfoElement> m_elements = new();

        private IApplicationData m_data;
        private string m_buildingId;

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is ShowSelectBuildingInfoContext obj)
            {
                Unsubscribe();
                m_data = obj.Data;
                m_buildingId = obj.BuildingId;
                var model = m_data.GetBuildingInfo(m_buildingId);
                m_data.OnUserResourcesChanged += RefreshCondition;
                BuildingSummary.Bind(m_name, m_level, obj.BuildingType, model.Level);
                var primaryEffect = model.Effects.Count > 0 ? model.Effects[0] : null;
                bool hasProduction = primaryEffect != null && primaryEffect.ResourceType is not
                    (GameResourceType.ProductionBonus or GameResourceType.StorageBonus);
                bool hasProductionBonus = primaryEffect?.ResourceType == GameResourceType.ProductionBonus;
                bool hasStorageBonus = primaryEffect?.ResourceType == GameResourceType.StorageBonus;

                if (hasProduction)
                {
                    m_description.text = Loc.Get(K.Buildings.Produces, UiNames.Resource(primaryEffect.ResourceType));
                    m_producedResource.sprite = PopupSprite(primaryEffect.Icon);
                }
                else if (hasProductionBonus)
                {
                    m_description.text = Loc.Get(K.Buildings.Boost);
                    m_producedResource.sprite = PopupSprite(primaryEffect.Icon);
                }
                else if (hasStorageBonus)
                {
                    m_description.text = Loc.Get(K.Buildings.Capacity);
                    m_producedResource.sprite = PopupSprite(primaryEffect.Icon);
                }
                else
                {
                    m_description.text = UiNames.BuildingDescription(obj.BuildingType);
                    m_producedResource.sprite = null;
                }

                UiTypography.Paragraph(m_description);
                InfoElement.FitHeightToText(m_description.transform.parent);
                m_producedResource.gameObject.SetActive(m_producedResource.sprite != null);
                m_icon.sprite = PopupSprite(model.Icon);

                InfoElement view = null;

                foreach (var effect in model.Effects)
                {
                    view = Instantiate(m_infoElement, m_effectRoot);
                    bool isProduction = hasProduction && effect == primaryEffect;
                    Sprite icon = PopupSprite(effect.Icon);
                    if (isProduction)
                        icon = Artwork?.Production ?? icon;
                    string value = effect.ResourceType == GameResourceType.ProductionBonus
                        ? UiFormat.Percent(effect.Value)
                        : effect.IsPositive ? UiFormat.Compact(effect.Value) : UiFormat.Loss(effect.Value);
                    if (hasProduction) value = Loc.Get(K.Common.PerMinute, value);
                    string label = isProduction ? Loc.Get(K.Common.Production) : UiNames.Resource(effect.ResourceType);
                    view.Init(icon, label, value,
                        effect.IsPositive ? m_positiveColor : m_negativeColor);
                    view.ShowSeparator(m_elements.Count > 0);
                    m_elements.Add(view);
                    view.gameObject.SetActive(true);
                }

                if (model.Storage != null)
                {
                    m_storageBlock.gameObject.SetActive(true);

                    view = Instantiate(m_capacityElement, m_storageRoot);
                    view.Init(Artwork?.Storage ?? PopupSprite(model.Storage.Icon), UiNames.Resource(model.Storage.ResourceType), UiFormat.Compact(model.Storage.Value), m_capacityColor);
                    m_elements.Add(view);
                    view.gameObject.SetActive(true);
                }
                else
                {
                    m_storageBlock.gameObject.SetActive(false);
                }

                DisplayCondition(model.Condition);
                ShowBuilding(context, obj.BuildingType, complete);
            }
        }

        private void RefreshCondition(UserResources _) => DisplayCondition(m_data.GetBuildingCondition(m_buildingId));

        private void DisplayCondition(ConditionModel condition)
        {
            m_conditionBlock.SetActive(condition != null);
            if (condition == null) return;

            Color color = condition.Limit switch
            {
                RateLimit.Storage => ProductionStatus.StorageColor,
                RateLimit.Input => new Color32(255, 156, 121, 255),
                _ => new Color32(193, 215, 132, 255)
            };
            m_conditionValue.text = ProductionStatus.Label(condition.Limit, condition.Efficiency == 0);
            m_conditionValue.color = color;
            m_efficiencyElement.InitValue(UiFormat.Percent((int)(condition.Efficiency * 100)), color);
            m_efficiencyElement.gameObject.SetActive(true);
        }

        private void Unsubscribe()
        {
            if (m_data != null) m_data.OnUserResourcesChanged -= RefreshCondition;
            m_data = null;
        }

        private void OnDestroy() => Unsubscribe();

        protected override void ClearPopup()
        {
            base.ClearPopup();
            Unsubscribe();
            foreach (var element in m_elements)
            {
                Destroy(element.gameObject);
            }

            m_elements.Clear();
        }
    }
}
