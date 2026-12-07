using Data.Enum;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowResourceContext : IShowPopupContext
    {
        public ShowResourceContext(PopupType popupType, GameResourceType resourceType)
        {
            PopupType = popupType;
            ResourceType = resourceType;
        }

        public PopupType PopupType { get; }
        public GameResourceType ResourceType { get; }
    }
}
