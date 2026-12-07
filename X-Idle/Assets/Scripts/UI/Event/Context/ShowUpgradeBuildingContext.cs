using Data.Model.Popup;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowUpgradeBuildingContext : IShowPopupContext
    {
        public ShowUpgradeBuildingContext(PopupType popupType, UpgradeBuildingContext upgradeBuildingContext)
        {
            PopupType = popupType;
            UpgradeBuildingContext = upgradeBuildingContext;
        }

        public PopupType PopupType { get; }
        public UpgradeBuildingContext UpgradeBuildingContext { get; }
    }
}
