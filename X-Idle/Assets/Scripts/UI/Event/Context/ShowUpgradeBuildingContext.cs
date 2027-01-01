using Data.Enum;
using Data.Model.Popup;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowUpgradeBuildingContext : IShowPopupContext
    {
        public ShowUpgradeBuildingContext(PopupType popupType, UpgradeBuildingContext upgradeBuildingContext,
            BuildingType buildingType)
        {
            PopupType = popupType;
            UpgradeBuildingContext = upgradeBuildingContext;
            BuildingType = buildingType;
        }

        public PopupType PopupType { get; }
        public UpgradeBuildingContext UpgradeBuildingContext { get; }
        public BuildingType BuildingType { get; }
    }
}
