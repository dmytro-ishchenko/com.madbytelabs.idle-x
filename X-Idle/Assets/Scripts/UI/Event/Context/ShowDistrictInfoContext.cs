using UI.Enum;

namespace UI.Event.Context
{
    internal class ShowDistrictInfoContext : IShowPopupContext
    {
        public ShowDistrictInfoContext(PopupType popupType)
        {
            PopupType = popupType;
        }

        public PopupType PopupType { get; }
    }
}
