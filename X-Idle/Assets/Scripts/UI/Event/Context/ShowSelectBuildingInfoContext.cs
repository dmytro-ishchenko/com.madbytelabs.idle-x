using Data;
using Data.Enum;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowSelectBuildingInfoContext : IShowPopupContext
    {
        public ShowSelectBuildingInfoContext(PopupType popupType, IApplicationData data, string buildingId,
            BuildingType buildingType)
        {
            PopupType = popupType;
            Data = data;
            BuildingId = buildingId;
            BuildingType = buildingType;
        }

        public PopupType PopupType { get; }
        public IApplicationData Data { get; }
        public string BuildingId { get; }
        public BuildingType BuildingType { get; }
    }
}
