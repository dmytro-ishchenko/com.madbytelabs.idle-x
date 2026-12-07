using Data.Model;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowBuildingContext : IShowPopupContext
    {
        public ShowBuildingContext(PopupType popupType, BuildingModel model)
        {
            PopupType = popupType;
            BuildingModel = model;
        }

        public BuildingModel BuildingModel { get; }
        public PopupType PopupType { get; }
    }
}
