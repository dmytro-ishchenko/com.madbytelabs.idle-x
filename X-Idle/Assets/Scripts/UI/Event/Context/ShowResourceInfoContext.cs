using Data.Model.Popup;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowResourceInfoContext : IShowPopupContext
    {
        public ShowResourceInfoContext(PopupType popupType, ResourceInfoContext resourceInfoContext)
        {
            PopupType = popupType;
            ResourceInfoContext = resourceInfoContext;
        }

        public PopupType PopupType { get; }
        public ResourceInfoContext ResourceInfoContext { get; }
    }
}
