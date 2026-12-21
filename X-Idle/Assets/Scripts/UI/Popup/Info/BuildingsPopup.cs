using System.Linq;
using Data.Enum;
using Data.Model;

namespace UI.Popup.Info
{
    internal sealed class BuildingsPopup : BuildingListPopup
    {
        private BuildingType? m_expanded;
        private IGrouping<BuildingType, BuildingModel>[] m_groupsByType;

        protected override string Heading => "BUILDINGS";
        protected override string Caption => "Select a building type";
        protected override int GroupCount => 1;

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
            m_count = 0;
            foreach (var group in m_groupsByType)
            {
                var template = group.First().Template;
                bool open = m_expanded == group.Key;
                Add(template.Name, $"{group.Count()}    {(open ? "−" : "+")}", template.IconSmall, Ink, () =>
                {
                    m_expanded = open ? null : group.Key;
                    Refresh();
                });
                if (open) AddBuildings(group);
            }

            if (m_count == 0) Add("No buildings yet", "", null, Secondary);
            LayoutGroup(0, 0);
            FinishRows();
        }
    }
}
