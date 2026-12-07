using Data.Model.Popup;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowCreateBuildingContext : IShowPopupContext
    {
        public ShowCreateBuildingContext(PopupType popupType, CreateBuildingContext createBuildingContext)
        {
            PopupType = popupType;
            CreateBuildingContext = createBuildingContext;
        }

        public PopupType PopupType { get; }
        public CreateBuildingContext CreateBuildingContext { get; }
    }
}
