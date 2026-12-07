using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowEmptyContext : IShowPopupContext
    {
        public ShowEmptyContext(PopupType popupType)
        {
            PopupType = popupType;
        }

        public PopupType PopupType { get; }
    }
}
