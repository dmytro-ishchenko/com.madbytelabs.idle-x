using TMPro;
using UI.Config;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup
{
    // The panel scales to the safe area. Use the same design width for fixed,
    // layout-driven and procedurally built headers so their glyphs agree on screen.
    [DisallowMultipleComponent]
    internal sealed class PopupHeader : MonoBehaviour
    {
        private const float DesignWidth = 1000;
        private const float TitleOffsetDown = 5f;
        // Reserve the close target (62 + 50) and a 14-unit gap on both sides.
        private const float TitleWidth = DesignWidth - 2 * (62 + 50 + 14);
        private RectTransform m_panel, m_close;
        private LayoutElement m_row;
        private float m_scale;
        internal TMP_Text Title { get; private set; }

        internal static void Attach(RectTransform panel)
        {
            var row = panel.Find("Header");
            var title = row ? row.GetComponentInChildren<TMP_Text>(true)
                : (panel.Find("Title") ?? panel.Find("DISTRICT INFO"))?.GetComponent<TMP_Text>();
            if (!title) return; // Journal and restoration build their content on first open.

            var header = panel.gameObject.AddComponent<PopupHeader>();
            header.m_panel = panel;
            header.m_close = (RectTransform)panel.Find("Close");
            header.Title = title;
            if (row)
            {
                row.GetComponent<HorizontalLayoutGroup>().enabled = false;
                header.m_row = row.GetComponent<LayoutElement>();
            }

            title.font = UIConfig.Instance.TutorialArtwork.Heading;
            UiTypography.SingleLine(title, UiTypography.Title);
            title.alignment = TextAlignmentOptions.Midline;
            var rect = title.rectTransform;
            rect.pivot = Vector2.one * .5f;
            rect.anchorMin = rect.anchorMax = row ? rect.pivot : new Vector2(.5f, 1);
            title.textWrappingMode = TextWrappingModes.Normal;
            rect.sizeDelta = new Vector2(TitleWidth, row ? 110 : 156);
            if (row)
                title.RegisterDirtyLayoutCallback(header.FitRow);
            else
                // Fit two lines above the fixed divider without changing the title font size.
                title.lineSpacing = -42;
            header.Resize();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (m_panel) Resize();
        }

        private void Resize()
        {
            float scale = m_panel.rect.width / DesignWidth;
            if (scale <= 0 || Mathf.Approximately(m_scale, scale)) return;
            m_scale = scale;
            Title.rectTransform.localScale = Vector3.one * scale;
            float centerFromAnchor = m_row ? 0f : 87f;
            Title.rectTransform.anchoredPosition = Vector2.down * ((centerFromAnchor + TitleOffsetDown) * scale);
            m_close.anchorMin = m_close.anchorMax = Vector2.one;
            m_close.pivot = Vector2.one * .5f;
            m_close.sizeDelta = Vector2.one * 100;
            m_close.localScale = Vector3.one * scale;
            m_close.anchoredPosition = new Vector2(-62, -61) * scale;
            if (m_row) FitRow();
        }

        private void FitRow()
        {
            if (m_scale <= 0) return;
            var rect = Title.rectTransform;
            float height = Mathf.Max(110, Mathf.Ceil(Title.GetPreferredValues(TitleWidth, Mathf.Infinity).y));
            if (!Mathf.Approximately(rect.sizeDelta.y, height))
                rect.sizeDelta = new Vector2(TitleWidth, height);
            m_row.preferredHeight = Mathf.Max(m_row.minHeight, height * m_scale);
        }

        private void OnDestroy()
        {
            if (Title && m_row) Title.UnregisterDirtyLayoutCallback(FitRow);
        }
    }
}
