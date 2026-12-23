using Data;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowSelectBuildingInfoContext : IShowPopupContext
    {
        public ShowSelectBuildingInfoContext(PopupType popupType, IApplicationData data, string buildingId)
        {
            PopupType = popupType;
            Data = data;
            BuildingId = buildingId;
        }

        public PopupType PopupType { get; }
        public IApplicationData Data { get; }
        public string BuildingId { get; }
    }
}
