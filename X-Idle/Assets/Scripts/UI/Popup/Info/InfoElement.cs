using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace UI.Popup.Info
{
    internal class InfoElement : MonoBehaviour
    {
        [SerializeField] private Image m_icon;
        [SerializeField] private TMP_Text m_name;
        [SerializeField] private TMP_Text m_value;
        [SerializeField] private Image m_status;
        [SerializeField] private Graphic m_separator;

        private bool m_hasLayout;

        public void Init(Sprite icon, string text, string value, Color color)
        {
            m_icon.sprite = icon;
            m_icon.gameObject.SetActive(icon != null);

            m_name.text = text;
            InitValue(value, color);
        }

        // Let the horizontal layout reserve the amount before wrapping the caption.
        // The parent vertical layout can then use the actual wrapped height.
        internal static void FitRow(TMP_Text name, TMP_Text value)
        {
            FitAmount(value);
            UiTypography.Paragraph(name);
            name.alignment = TextAlignmentOptions.Left;
            FitHeightToText(name.transform.parent);
        }

        // The locked plot uses anchored columns without a horizontal layout group.
        internal void FitAnchoredColumns()
        {
            var amount = m_value.rectTransform;
            var label = m_name.rectTransform;
            float width = m_value.GetComponent<LayoutElement>().preferredWidth;
            amount.anchorMin = new Vector2(amount.anchorMax.x, amount.anchorMin.y);
            amount.offsetMin = new Vector2(-width, amount.offsetMin.y);
            label.anchorMax = new Vector2(amount.anchorMax.x, label.anchorMax.y);
            label.offsetMax = new Vector2(-width - 12f, label.offsetMax.y);
        }

        internal void FitAmount() => FitAmount(m_value);

        private static void FitAmount(TMP_Text value)
        {
            UiTypography.SingleLine(value, UiTypography.Metric);
            var amount = value.GetComponent<LayoutElement>();
            amount.minWidth = amount.preferredWidth = string.IsNullOrEmpty(value.text)
                ? 0 : UiTypography.Width(value) + 6;
        }

        internal static void FitHeightToText(Transform row)
        {
            if (!row.TryGetComponent<LayoutElement>(out var size)) return;
            // Ignore the source resolution of sprites when measuring the row.
            foreach (Transform child in row)
                if (child.TryGetComponent<Image>(out _) && child.TryGetComponent<LayoutElement>(out var icon))
                    icon.preferredHeight = 0;
            if (row.TryGetComponent<HorizontalLayoutGroup>(out var group))
                group.padding.top = group.padding.bottom = 8;
            size.preferredHeight = -1;
        }

        public void ShowStatus(Sprite sprite)
        {
            if (m_status == null)
                return;

            m_status.sprite = sprite;
            m_status.gameObject.SetActive(sprite != null);
        }

        public void ShowSeparator(bool visible)
        {
            if (m_separator != null)
                m_separator.gameObject.SetActive(visible);
        }

        public void InitValue(string value, Color color)
        {
            m_value.color = color;
            if (m_hasLayout && m_value.text == value)
                return;
            m_value.text = value;
            FitRow(m_name, m_value);
            m_hasLayout = true;
        }
    }
}