using System;
using System.Collections.Generic;
using Data.Model.Popup;
using TMPro;
using UI.Config;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal class BuildingInfoPopup : BasePopup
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

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is ShowSelectBuildingInfoContext obj)
            {
                var model = obj.SelectBuildingInfo;
                m_name.text = model.Name;
                m_level.text = $"Lv. {model.Level}";
                var primaryEffect = model.Effects.Count > 0 ? model.Effects[0] : null;
                bool hasProduction = primaryEffect != null && primaryEffect.Value.EndsWith("/m", StringComparison.Ordinal);
                bool hasProductionBonus = !hasProduction && primaryEffect?.Text == "Production";
                bool hasStorageBonus = !hasProduction && primaryEffect?.Text == "Storage";

                if (hasProduction)
                {
                    m_description.text = $"Produces {primaryEffect.Text}";
                    m_producedResource.sprite = PopupSprite(primaryEffect.Icon);
                }
                else if (hasProductionBonus)
                {
                    m_description.text = "Increases production";
                    m_producedResource.sprite = Artwork?.Production ?? PopupSprite(primaryEffect.Icon);
                }
                else if (hasStorageBonus)
                {
                    m_description.text = "Increases storage capacity";
                    m_producedResource.sprite = Artwork?.Storage ?? PopupSprite(primaryEffect.Icon);
                }
                else
                {
                    m_description.text = model.Description;
                    m_producedResource.sprite = null;
                }

                m_producedResource.gameObject.SetActive(m_producedResource.sprite != null);
                m_icon.sprite = PopupSprite(model.Icon);

                InfoElement view = null;

                foreach (var effect in model.Effects)
                {
                    view = Instantiate(m_infoElement, m_effectRoot);
                    bool isProduction = hasProduction && effect == primaryEffect;
                    bool isProductionBonus = hasProductionBonus && effect == primaryEffect;
                    bool isStorageBonus = hasStorageBonus && effect == primaryEffect;
                    Sprite icon = PopupSprite(effect.Icon);
                    if (isProduction || isProductionBonus)
                        icon = Artwork?.Production ?? icon;
                    else if (isStorageBonus)
                        icon = Artwork?.Storage ?? icon;
                    string value = isProduction ? effect.Value.TrimStart('+') : effect.Value;
                    if (value.EndsWith(" /m", StringComparison.Ordinal))
                        value = value.Replace(" /m", " / min");
                    string label = isProduction ? "Production" : isProductionBonus ? "Production bonus" : isStorageBonus ? "Storage bonus" : effect.Text;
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
                    view.Init(Artwork?.Storage ?? PopupSprite(model.Storage.Icon), model.Storage.Text, model.Storage.Value, m_capacityColor);
                    m_elements.Add(view);
                    view.gameObject.SetActive(true);
                }
                else
                {
                    m_storageBlock.gameObject.SetActive(false);
                }

                if (model.Condition != null)
                {
                    m_conditionBlock.gameObject.SetActive(true);

                    Color color = UIConfig.Instance.Condition100;

                    if (model.Condition.Value == 0)
                        color = UIConfig.Instance.Condition0;
                    else if (model.Condition.Value < 30)
                        color = UIConfig.Instance.Condition30;
                    else if (model.Condition.Value < 60)
                        color = UIConfig.Instance.Condition60;
                    else if (model.Condition.Value < 90)
                        color = UIConfig.Instance.Condition90;

                    m_conditionValue.text = $"{model.Condition.Value}%";
                    m_efficiencyElement.InitValue($"{model.Condition.Value}%", model.Condition.Value >= 100 ? m_positiveColor : color);
                    m_efficiencyElement.gameObject.SetActive(true);
                }
                else
                {
                    m_conditionBlock.gameObject.SetActive(false);
                }

                base.Show(context, complete);
            }
        }

        public override void Close(Action complete = null)
        {
            ClearPopup();

            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            foreach (var element in m_elements)
            {
                Destroy(element.gameObject);
            }

            m_elements.Clear();
        }
    }
}
