using System;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowCurtainsContext: IShowPopupContext
    {
        public ShowCurtainsContext(PopupType popupType)
        {
            PopupType = popupType;
            Message = "Loading city…";
            Time = 0;
            Immediately = true;
            OnStateChanged = null;
            HoldForNavigation = false;
        }

        public ShowCurtainsContext(PopupType popupType, float time, bool immediately, Action<CurtainsState> onStateChanged,
            string message = "Loading city…", bool holdForNavigation = false)
        {
            Time = time;
            OnStateChanged = onStateChanged;
            PopupType = popupType;
            Immediately = immediately;
            Message = message;
            HoldForNavigation = holdForNavigation;
        }

        public PopupType PopupType { get; }
        public float Time { get; }
        public string Message { get; }
        public bool HoldForNavigation { get; }
        public bool Immediately { get; }
        public Action<CurtainsState> OnStateChanged { get; }
    }
}
