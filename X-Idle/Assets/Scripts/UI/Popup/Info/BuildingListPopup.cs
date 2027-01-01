using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using System.Collections.Generic;
using Data;
using Data.Enum;
using Data.Model;
using UI.Enum;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal abstract class BuildingListPopup : BasePopup
    {
        [SerializeField] private ScrollRect m_scroll;
        [SerializeField] private GoToBuildingPopup m_confirmation;
        protected IApplicationData m_data;
        private Action<BuildingModel> m_visit;

        protected abstract void Populate();
        protected void Visit(BuildingModel building) => m_visit?.Invoke(building);

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            var args = (ShowBuildingListContext)context;
            m_data = args.Data;
            m_visit = args.Visit;
            m_scroll.StopMovement();
            m_scroll.content.anchoredPosition = Vector2.zero;
            Populate();
            base.Show(context, complete);
        }

        protected override void RequestClose()
        {
            // The outer dimmer is still visible around the nested visit confirmation.
            if (m_confirmation && m_confirmation.gameObject.activeSelf)
                m_confirmation.Hide();
            else
                base.RequestClose();
        }

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            m_data = null;
            m_visit = null;
            if (m_confirmation != null)
                m_confirmation.Hide();
        }

        protected void OnDestroy() => ClearPopup();

        protected void AddBuildings(BuildingListSection section, IEnumerable<BuildingModel> buildings)
        {
            foreach (var building in buildings)
                AddBuilding(section, building);
        }

        protected void AddBuilding(BuildingListSection section, BuildingModel building,
            string rates = null, string status = null, Color? color = null)
        {
            string district = UiNames.District(building.DistrictOwner);
            var template = building.Template;
            string name = UiNames.Building(template.BuildingContext.BuildingType);
            string title = rates == null ? name : Loc.Get(K.Buildings.List.Detail, name, building.Level, district);
            string value = rates == null
                ? Loc.Get(K.Buildings.List.Location, building.Level, district)
                : Loc.Get(K.Buildings.List.Production, rates, status);
            section.Add(title, value, PopupSprite(template.IconSmall),
                () => m_confirmation.Show(building, district, PopupSprite(template.IconWide ?? template.IconSmall), m_visit),
                child: true, color: color);
        }

        protected void FinishRows()
        {
            // Keep the current scroll position when collapsing a group near the end of the list.
            var content = m_scroll.content;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float limit = Mathf.Max(0, content.rect.height - m_scroll.viewport.rect.height);
            if (content.anchoredPosition.y > limit)
            {
                m_scroll.StopMovement();
                content.anchoredPosition = new Vector2(0, limit);
            }
        }
    }
}

namespace UI.Event.Context
{
    internal readonly struct ShowBuildingListContext : IShowPopupContext
    {
        public ShowBuildingListContext(PopupType popupType, IApplicationData data, Action<BuildingModel> visit)
        {
            PopupType = popupType;
            Data = data;
            Visit = visit;
        }

        public PopupType PopupType { get; }
        public IApplicationData Data { get; }
        public Action<BuildingModel> Visit { get; }
    }
}
