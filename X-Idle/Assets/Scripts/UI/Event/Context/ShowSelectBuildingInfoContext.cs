using Data.Model.Popup;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowSelectBuildingInfoContext : IShowPopupContext
    {
        public ShowSelectBuildingInfoContext(PopupType popupType, SelectBuildingInfo selectBuildingInfo)
        {
            PopupType = popupType;
            SelectBuildingInfo = selectBuildingInfo;
        }

        public PopupType PopupType { get; }
        public SelectBuildingInfo SelectBuildingInfo { get; }
    }
}
