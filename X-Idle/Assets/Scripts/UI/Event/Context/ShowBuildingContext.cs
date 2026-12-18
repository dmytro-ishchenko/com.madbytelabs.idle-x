using Data;
using Data.Model;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowBuildingContext : IShowPopupContext
    {
        public ShowBuildingContext(PopupType popupType, BuildingModel model,
            IApplicationData applicationData = null)
        {
            PopupType = popupType;
            BuildingModel = model;
            ApplicationData = applicationData;
        }

        public BuildingModel BuildingModel { get; }
        public IApplicationData ApplicationData { get; }
        public PopupType PopupType { get; }
    }
}
