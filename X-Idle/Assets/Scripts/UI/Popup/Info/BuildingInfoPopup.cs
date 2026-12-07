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
                m_name.text = model.Name.ToUpperInvariant();
                m_level.text = $"Lv.{model.Level}";
                m_description.text = model.Description;
                m_icon.sprite = model.Icon;

                InfoElement view = null;

                foreach (var effect in model.Effects)
                {
                    view = Instantiate(m_infoElement, m_effectRoot);
                    view.Init(effect.Icon, $"{effect.Text}", $"{effect.Value}",
                        effect.IsPositive ? m_positiveColor : m_negativeColor);
                    m_elements.Add(view);
                    view.gameObject.SetActive(true);
                }

                if (model.Storage != null)
                {
                    m_storageBlock.gameObject.SetActive(true);

                    view = Instantiate(m_capacityElement, m_storageRoot);
                    view.Init(model.Storage.Icon, $"{model.Storage.Text}", $"{model.Storage.Value}", m_capacityColor);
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

                    m_efficiencyElement.InitValue($"{model.Condition.Value}%", color);
                    m_efficiencyElement.gameObject.SetActive(true);
                }
                else
                {
                    m_conditionBlock.gameObject.SetActive(false);
                }

                base.Show(context, complete);
                resizer.Recalculate();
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
