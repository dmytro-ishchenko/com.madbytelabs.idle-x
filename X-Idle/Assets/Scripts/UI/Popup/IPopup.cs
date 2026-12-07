using System;
using UI.Event.Context;

namespace UI.Popup
{
    internal interface IPopup
    {
        bool IsActive { get; }
        void Show(IShowPopupContext context, Action complete = null);
        void Close(Action complete = null);
        void CloseImmediately();
    }
}
