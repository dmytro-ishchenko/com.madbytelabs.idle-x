using System.Linq;
using Data.Enum;
using Data.Model;
using UnityEngine;

namespace UI.Popup.Info
{
    internal sealed class BuildingsPopup : BuildingListPopup
    {
        [SerializeField] private BuildingListSection m_buildings;
        private BuildingType? m_expanded;
        private IGrouping<BuildingType, BuildingModel>[] m_groupsByType;

        protected override void Populate()
        {
            m_groupsByType = m_data.UserBuildingsData.GetBuiltGroups(m_data.UserPlaceHolderData);
            Refresh();
        }

        protected override void ClearPopup()
        {
            m_groupsByType = null;
            m_expanded = null;
            base.ClearPopup();
        }

        private void Refresh()
        {
            m_buildings.Begin();
            foreach (var group in m_groupsByType)
            {
                var template = group.First().Template;
                bool open = m_expanded == group.Key;
                m_buildings.Add(UiNames.Building(template.BuildingContext.BuildingType),
                    UiFormat.Group(group.Count().ToString(), open), PopupSprite(template.IconSmall), () =>
                {
                    m_expanded = open ? null : group.Key;
                    Refresh();
                });
                if (open) AddBuildings(m_buildings, group);
            }

            m_buildings.Finish();
            FinishRows();
        }
    }
}
