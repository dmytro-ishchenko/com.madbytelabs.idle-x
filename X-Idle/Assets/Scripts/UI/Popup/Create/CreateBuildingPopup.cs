using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Data;
using Data.Enum;
using Data.Events;
using Data.Interface;
using Data.Model;
using Data.Model.Popup;
using Data.Utility;
using TMPro;
using UI.Controller;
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
        [SerializeField] private GameObject m_selectionHint;
        [SerializeField] private ScrollRect m_costScroll;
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

        internal BuildingElement Selection => m_selected;
        internal Transform BuildTarget => m_createButton.transform;

        internal void HighlightBuilding(BuildingType type)
        {
            var row = m_elements.FirstOrDefault(item => item.Template.BuildingContext.BuildingType == type);
            if (!row) return;
            Select(row);
            Canvas.ForceUpdateCanvases();
            m_scrollRect.verticalNormalizedPosition = 1f -
                row.transform.GetSiblingIndex() / (float)Math.Max(1, m_elements.Count - 1);
        }

        internal BuildingElement GetAvailableRow(BuildingType type)
        {
            foreach (var row in m_elements)
            {
                if (row.IsAvailable && row.Template.BuildingContext.BuildingType == type)
                {
                    return row;
                }
            }

            return null;
        }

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

            RefreshAvailability(m_data.UserResources);
            m_data.OnUserResourcesChanged += RefreshAvailability;
            m_createButton.onClick.AddWithSound(Build);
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
            m_selectionHint.SetActive(false);
            m_details.gameObject.SetActive(true);
            m_buildingName.text = UiNames.Building(template.BuildingContext.BuildingType);
            m_buildingDescription.text = UiNames.ShortDescription(template.BuildingContext.BuildingType);
            ClearCosts();
            RefreshAvailability(m_data.UserResources);

            m_costScroll.StopMovement();
            m_costScroll.content.anchoredPosition = Vector2.zero;
        }

        private void RefreshAvailability(UserResources _)
        {
            bool orderChanged = false;
            foreach (var row in m_elements)
            {
                var requirements = m_data.GetCreateBuildingContext(row.Template);
                string reason = GetUnavailableReason(requirements);
                bool available = reason == null;
                orderChanged |= available != row.IsAvailable;
                row.SetAvailability(available, available ? Cream : Unmet);
                if (row == m_selected)
                    ShowRequirements(requirements, reason);
            }

            if (orderChanged)
                SortBuildings();
        }

        private void SortBuildings()
        {
            int index = 0;
            foreach (var row in m_elements.OrderByDescending(row => row.IsAvailable))
            {
                if (row.transform.GetSiblingIndex() != index)
                    row.transform.SetSiblingIndex(index);
                index++;
            }
        }

        // A discounted quote can include fractional units, even for a whole-number base cost.
        private static string FormatCost(float amount) =>
            amount is > 0 and < 0.01f ? "<0.01" : amount.ToString("0.##", CultureInfo.InvariantCulture);

        private static string GetUnavailableReason(CreateBuildingRequirementsContext requirements)
        {
            if (requirements.Buildings != null)
                foreach (var building in requirements.Buildings)
                    if (building.Level < building.RequireLevel)
                        return Loc.Get(K.Notifications.RequiresLevel, UiNames.Building(building.BuildingType), building.RequireLevel);

            if (requirements.Resources != null)
                foreach (var resource in requirements.Resources)
                    if (resource.Count < resource.RequireAmount)
                        return Loc.Get(K.Notifications.NeedsMore, FormatCost(resource.RequireAmount - resource.Count), UiNames.Resource(resource.ResourceType));

            if (!requirements.HasValidCost)
            {
                return Loc.Get(K.Notifications.CostMissing);
            }

            return requirements.MeetsRequirements ? null : Loc.Get(K.Notifications.ConstructionUnavailable);
        }

        private void ShowRequirements(CreateBuildingRequirementsContext requirements, string reason)
        {
            int row = 0;
            if (requirements.Buildings != null)
                foreach (var building in requirements.Buildings)
                {
                    bool met = building.Level >= building.RequireLevel;
                    SetCost(row++, Artwork?.BuildingRequirement, UiNames.Building(building.BuildingType), Loc.Get(K.Common.Level, building.RequireLevel), met, true);
                }

            bool hasCost = false;
            if (requirements.Resources != null)
                foreach (var resource in requirements.Resources)
                {
                    hasCost |= resource.RequireAmount > 0;
                    bool met = resource.Count >= resource.RequireAmount;
                    SetCost(row++, Artwork?.GetResource(resource.ResourceType), Loc.Get(K.Construction.Cost),
                        Loc.Get(K.Common.ResourceAmount, FormatCost(resource.RequireAmount), UiNames.Resource(resource.ResourceType)), met, !met);
                }

            if (!hasCost && requirements.HasValidCost)
                SetCost(row++, null, Loc.Get(K.Construction.Cost), Loc.Get(K.Construction.Free), true, false);

            SetCost(row, Artwork?.WorkDuration, Loc.Get(K.Construction.BuildTime), WorkDisplay.Duration(requirements.DurationSeconds),
                met: true, showStatus: false);
            m_createButton.interactable = reason == null;
            m_createButton.gameObject.SetActive(reason == null);
            m_reason.transform.parent.gameObject.SetActive(reason != null);
            m_reason.text = reason ?? string.Empty;
        }

        private void Build()
        {
            if (m_selected == null || GetUnavailableReason(m_data.GetCreateBuildingContext(m_selected.Template)) != null)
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

        private void OnDestroy() => UnbindResources();

        private void UnbindResources()
        {
            if (m_data == null)
                return;

            m_data.OnUserResourcesChanged -= RefreshAvailability;
            m_data = null;
        }

        protected override void ClearPopup()
        {
            UnbindResources();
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
            m_createButton.interactable = false;
            m_createButton.gameObject.SetActive(true);
            m_selectionHint.SetActive(true);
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

        private void SetCost(int index, Sprite icon, string label, string value, bool met, bool showStatus)
        {
            if (index == m_costs.Count)
                m_costs.Add(Instantiate(m_row, m_costRows));

            var row = m_costs[index];
            row.Init(PopupSprite(icon), label, value, met ? Cream : Unmet);
            row.ShowStatus(showStatus ? (met ? m_requirementMet : m_requirementUnmet) : null);
            row.ShowSeparator(index > 0);
            row.gameObject.SetActive(true);
        }
    }
}
