using System;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowCurtainsContext: IShowPopupContext
    {
        public ShowCurtainsContext(PopupType popupType)
        {
            PopupType = popupType;
            Time = 0;
            Immediately = true;
            OnStateChanged = null;
        }

        public ShowCurtainsContext(PopupType popupType, float time, bool immediately, Action<CurtainsState> onStateChanged)
        {
            Time = time;
            OnStateChanged = onStateChanged;
            PopupType = popupType;
            Immediately = immediately;
        }

        public PopupType PopupType { get; }
        public float Time { get; }
        public bool Immediately { get; }
        public Action<CurtainsState> OnStateChanged { get; }
    }
}
