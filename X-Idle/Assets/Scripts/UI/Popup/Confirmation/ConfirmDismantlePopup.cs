using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Data;
using Data.Model;
using Data.Model.Popup;
using Data.Enum;
using Data.Events;
using TMPro;
using UI.Event;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Confirmation
{
    internal class ConfirmDismantlePopup : BasePopup
    {
        [SerializeField] private TMP_Text m_name;
        [SerializeField] private Image m_icon;
        [SerializeField] private TMP_Text m_level;
        [SerializeField] private Button m_dismantleButton;
        [SerializeField] private TMP_Text m_description;
        private Func<IReadOnlyList<ResourceRewardModel>> m_getDismantleLoss;
        private IApplicationData m_data;

        private void OnUserResourcesChanged(UserResources _) => RefreshDescription();

        private void RefreshDescription()
        {
            if (m_description == null)
                return;
            var losses = m_getDismantleLoss?.Invoke();
            var message = "This will free the building plot.";
            if (losses is { Count: > 0 })
            {
                var amounts = losses.Select(loss =>
                    $"{loss.Amount.ToString("0.##", CultureInfo.InvariantCulture)} {loss.ResourceName}");
                message += "\nResources lost on dismantle\n" + string.Join(", ", amounts);
            }
            if (message == m_description.text)
                return;
            m_description.text = message;
            var layout = m_description.GetComponent<LayoutElement>();
            if (layout != null)
                layout.preferredHeight = Mathf.Max(69f, m_description.preferredHeight);
        }

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is ShowBuildingContext model)
            {
                m_name.text = model.BuildingModel.Template.Name;
                m_icon.sprite = PopupSprite(model.BuildingModel.Template.IconWide);
                m_level.text = $"Lv. {model.BuildingModel.Level}";
                m_data = model.ApplicationData;
                if (m_data != null)
                {
                    m_getDismantleLoss = () => m_data.GetDismantleLoss(model.BuildingModel);
                    m_data.OnUserResourcesChanged += OnUserResourcesChanged;
                }
                RefreshDescription();
                m_dismantleButton.onClick.AddListener(() =>
                {
                    Node.TriggerEvent(new BuildingProcessEventArgs(model.BuildingModel.Id, model.BuildingModel.Template.Id, BuildingActionType.DismantleBuildingRequest));
                    Close();
                });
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
            if (m_data != null)
                m_data.OnUserResourcesChanged -= OnUserResourcesChanged;
            m_data = null;
            m_getDismantleLoss = null;
            RefreshDescription();
            m_dismantleButton.onClick.RemoveAllListeners();
        }
    }
}
