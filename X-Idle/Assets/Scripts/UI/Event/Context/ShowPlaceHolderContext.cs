using Data.Model.Popup;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowPlaceHolderContext: IShowPopupContext
    {
        public ShowPlaceHolderContext(PopupType popupType, PlaceHolderContext placeHolderContext,
            bool clearingRubble)
        {
            PopupType = popupType;
            PlaceHolderContext = placeHolderContext;
            ClearingRubble = clearingRubble;
        }

        public PopupType PopupType { get; }
        public PlaceHolderContext PlaceHolderContext { get; }
        public bool ClearingRubble { get; }
    }
}
