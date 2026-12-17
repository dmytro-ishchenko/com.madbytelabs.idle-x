using System;
using System.Collections.Generic;
using Data;
using Data.Enum;
using Data.Events;
using Data.Interface;
using Data.Utility;
using TMPro;
using UI.Event.Context;
using UI.Popup.Info;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Create
{
    internal class CreateBuildingPopup : BasePopup
    {
        private static readonly Color Cream = new Color32(235, 211, 177, 255);
        private static readonly Color Unmet = new Color32(220, 126, 99, 255);
        [SerializeField] private BuildingElement m_source;
        [SerializeField] private Transform m_buildingListRoot;
        [SerializeField] private ScrollRect m_scrollRect;
        [SerializeField] private TMP_Text m_buildingName;
        [SerializeField] private TMP_Text m_buildingDescription;
        [SerializeField] private Transform m_details;
        [SerializeField] private Transform m_costRows;
        [SerializeField] private InfoElement m_row;
        [SerializeField] private Button m_createButton;
        [SerializeField] private TMP_Text m_reason;
        private readonly List<BuildingElement> m_elements = new();
        [SerializeField] private Sprite m_requirementMet;
        [SerializeField] private Sprite m_requirementUnmet;
        private readonly List<InfoElement> m_costs = new();
        private string m_plotId;
        private BuildingElement m_selected;
        private IApplicationData m_data;

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is not ShowCreateBuildingContext show)
                return;

            ClearPopup();
            var model = show.CreateBuildingContext;
            m_plotId = model.PlaceholderId;
            m_data = model.ApplicationData;
            foreach (var template in model.Buildings)
            {
                var row = Instantiate(m_source, m_buildingListRoot);
                row.Init(template, PopupSprite(template.Icon));
                row.Select(false);
                row.OnSelect += Select;
                row.gameObject.SetActive(true);
                m_elements.Add(row);
            }

            m_createButton.onClick.AddListener(Build);
            base.Show(context, complete);
            Canvas.ForceUpdateCanvases();
            m_scrollRect.verticalNormalizedPosition = 1f;
        }

        private void Select(BuildingElement selection)
        {
            foreach (var item in m_elements)
                item.Select(item == selection);
            m_selected = selection;
            IBuildingTemplate template = selection.Template;
            m_details.gameObject.SetActive(true);
            m_buildingName.text = template.Name;
            m_buildingDescription.text = template.ShortDescription;
            ClearCosts();

            var requirements = m_data.GetCreateBuildingContext(template);
            string reason = null;
            if (requirements.Buildings != null)
                foreach (var building in requirements.Buildings)
                {
                    bool met = building.Level >= building.RequireLevel;
                    Add(Artwork?.BuildingRequirement, building.Name, $"Lv. {building.RequireLevel}", met, true);
                    if (!met)
                        reason ??= $"{building.Name} Lv. {building.RequireLevel} required";
                }

            bool hasCost = false;
            if (requirements.Resources != null)
                foreach (var resource in requirements.Resources)
                {
                    hasCost |= resource.RequireAmount > 0;
                    bool met = resource.Count >= resource.RequireAmount;
                    Add(Artwork?.GetResource(resource.ResourceType), "Cost",
                        $"{DataUtility.ValueToString(resource.RequireAmount)} {resource.Name}", met, !met);
                    if (!met)
                        reason ??= $"Need {DataUtility.ValueToString(resource.RequireAmount - resource.Count)} more {resource.Name}";
                }

            if (!hasCost)
                Add(null, "Cost", "Free", true, false);
            m_createButton.gameObject.SetActive(reason == null);
            m_reason.transform.parent.gameObject.SetActive(reason != null);
            m_reason.text = reason ?? string.Empty;
        }

        private void Build()
        {
            if (m_selected == null)
                return;
            Node.TriggerEvent(new BuildingProcessEventArgs(m_plotId, m_selected.Template.Id,
                BuildingActionType.CreateBuildingRequest));
            Close();
        }

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            foreach (var item in m_elements)
            {
                item.OnSelect -= Select;
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
            m_elements.Clear();
            ClearCosts();
            m_selected = null;
            m_createButton.onClick.RemoveListener(Build);
            m_createButton.gameObject.SetActive(false);
            m_reason.transform.parent.gameObject.SetActive(false);
            m_details.gameObject.SetActive(false);
        }

        private void ClearCosts()
        {
            foreach (var item in m_costs)
            {
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
            m_costs.Clear();
        }

        private void Add(Sprite icon, string label, string value, bool met, bool showStatus)
        {
            var row = Instantiate(m_row, m_costRows);
            row.Init(PopupSprite(icon), label, value, met ? Cream : Unmet);
            row.ShowStatus(showStatus ? (met ? m_requirementMet : m_requirementUnmet) : null);
            row.ShowSeparator(m_costs.Count > 0);
            row.gameObject.SetActive(true);
            m_costs.Add(row);
        }
    }
}
