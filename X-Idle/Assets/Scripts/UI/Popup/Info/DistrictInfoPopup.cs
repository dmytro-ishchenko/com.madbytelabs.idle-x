using System;
using UI.Event.Context;


namespace UI.Popup.Info
{
    internal class DistrictInfoPopup : BasePopup
    {
        public override void Show(IShowPopupContext context, Action complete = null)
        {
            base.Show(context, complete);
        }

        public override void Close(Action complete = null)
        {
            base.Close(complete);
        }
    }
}
