using Data.Model.Popup;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowPlaceHolderContext: IShowPopupContext
    {
        public ShowPlaceHolderContext(PopupType popupType, PlaceHolderContext placeHolderContext)
        {
            PopupType = popupType;
            PlaceHolderContext = placeHolderContext;
        }

        public PopupType PopupType { get; }
        public PlaceHolderContext PlaceHolderContext { get; }
    }
}
