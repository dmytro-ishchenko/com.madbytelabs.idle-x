using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup
{
    // Both choices keep the same type size. A long caption costs another row.
    internal sealed class AdaptiveActions : MonoBehaviour
    {
        private const float Padding = 20;
        private const float Height = 112;
        private const float Gap = 20;
        internal const float ExtraHeight = Height + Gap;
        private TMP_Text m_cancel, m_accept;
        private string m_lastCancel, m_lastAccept;
        private float m_lastWidth;
        private Action<float> m_setExtraHeight;
        private float m_inset, m_bottom;
        internal bool Stacked { get; private set; }

        internal static void Attach(RectTransform row)
        {
            row.GetComponent<HorizontalLayoutGroup>().enabled = false;
            var layout = row.GetComponent<LayoutElement>();
            Bind(row, row.GetChild(0), row.GetChild(1), 0, 0, extra => layout.preferredHeight = Height + extra);
        }

        internal static AdaptiveActions Bind(RectTransform parent, Transform cancel, Transform accept,
            float inset, float bottom, Action<float> setExtraHeight)
        {
            var actions = parent.gameObject.AddComponent<AdaptiveActions>();
            actions.m_inset = inset;
            actions.m_bottom = bottom;
            actions.m_cancel = Prepare(cancel);
            actions.m_accept = Prepare(accept);
            actions.m_setExtraHeight = setExtraHeight;
            actions.m_cancel.RegisterDirtyLayoutCallback(actions.Refresh);
            actions.m_accept.RegisterDirtyLayoutCallback(actions.Refresh);
            actions.Refresh();
            return actions;
        }

        private static TMP_Text Prepare(Transform button)
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            UiTypography.SingleLine(label, UiTypography.Action);
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one * .5f;
            rect.offsetMin = new Vector2(Padding, 4);
            rect.offsetMax = -rect.offsetMin;
            return label;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (m_setExtraHeight != null) Refresh();
        }

        private void Refresh()
        {
            float width = ((RectTransform)transform).rect.width - 2 * m_inset;
            if (width <= 0 || (Mathf.Approximately(width, m_lastWidth) &&
                m_lastCancel == m_cancel.text && m_lastAccept == m_accept.text)) return;
            m_lastWidth = width;
            m_lastCancel = m_cancel.text;
            m_lastAccept = m_accept.text;
            Stacked = Arrange(m_cancel, m_accept, width, m_inset, m_bottom);
            m_setExtraHeight(Stacked ? ExtraHeight : 0);
        }

        internal static bool Arrange(TMP_Text cancel, TMP_Text accept, float width, float inset, float bottom)
        {
            float half = (width - Gap) / 2;
            bool stacked = Mathf.Max(UiTypography.Width(cancel), UiTypography.Width(accept)) + Padding * 2 > half;
            Position((RectTransform)cancel.transform.parent, inset, bottom + (stacked ? Height + Gap : 0));
            Position((RectTransform)accept.transform.parent, inset + (stacked ? 0 : half + Gap), bottom);
            return stacked;

            void Position(RectTransform button, float x, float y)
            {
                button.anchorMin = button.anchorMax = button.pivot = Vector2.zero;
                button.sizeDelta = new Vector2(stacked ? width : half, Height);
                button.anchoredPosition = new Vector2(x, y);
            }
        }

        private void OnDestroy()
        {
            if (m_cancel) m_cancel.UnregisterDirtyLayoutCallback(Refresh);
            if (m_accept) m_accept.UnregisterDirtyLayoutCallback(Refresh);
        }
    }
}
