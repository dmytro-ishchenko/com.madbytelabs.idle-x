using System;
using UI.Event;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup.Confirmation
{
    internal class ConfirmResetProgress : BasePopup
    {
        [SerializeField] private Button m_buttonReset;

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            m_buttonReset.onClick.AddListener(() =>
            {
                Node.TriggerEvent(new ResetProgressEventArgs());
                Close();
            });
            base.Show(context, complete);
        }

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            m_buttonReset.onClick.RemoveAllListeners();
            base.ClearPopup();
        }
    }
}
