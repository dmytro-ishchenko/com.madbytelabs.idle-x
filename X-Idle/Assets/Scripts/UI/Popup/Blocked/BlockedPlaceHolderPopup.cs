using System;
using TMPro;
using UI.Event.Context;
using UnityEngine;

namespace UI.Popup.Blocked
{
    internal class BlockedPlaceHolderPopup : BasePopup
    {
        [SerializeField] private TMP_Text m_description;

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is ShowPlaceHolderContext obj)
            {
                base.Show(context, complete);
            }
        }
    }
}
