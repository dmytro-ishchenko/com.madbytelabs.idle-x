using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using UI.Enum;

namespace UI.Event.Context
{
    internal struct ShowCurtainsContext: IShowPopupContext
    {
        public ShowCurtainsContext(PopupType popupType) : this(popupType, 0, true, null)
        {
        }

        public ShowCurtainsContext(PopupType popupType, float time, bool immediately, Action<CurtainsState> onStateChanged,
            string message = null, bool holdForNavigation = false, float? revealTime = null)
        {
            Time = time;
            OnStateChanged = onStateChanged;
            PopupType = popupType;
            Immediately = immediately;
            Message = message ?? Loc.Get(K.Hud.Loading);
            HoldForNavigation = holdForNavigation;
            RevealTime = revealTime;
        }

        public PopupType PopupType { get; }
        public float Time { get; }
        public string Message { get; }
        public bool HoldForNavigation { get; }
        public float? RevealTime { get; }
        public bool Immediately { get; }
        public Action<CurtainsState> OnStateChanged { get; }
    }
}
