using TMPro;
using UnityEngine;

namespace UI
{
    internal static class UiTypography
    {
        internal const float Metric = 44f;
        internal const float Body = 40f;
        internal const float Section = 46f;
        internal const float Title = 60f;
        internal const float Action = 52f;
        internal const float MenuItem = 40f;
        internal const float MapLabel = 34f;

        internal static void SingleLine(TMP_Text label, float size)
        {
            label.enableAutoSizing = false;
            label.fontSize = size;
            label.characterHorizontalScale = 1f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
        }

        internal static void ActionLabel(TMP_Text label) => FitLine(label, 46, Action);

        internal static void Paragraph(TMP_Text label)
        {
            SingleLine(label, Body);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = TextAlignmentOptions.Center;
        }

        internal static void FitLine(TMP_Text label, float minimum, float maximum)
        {
            SingleLine(label, maximum);
            label.fontSizeMin = minimum;
            label.fontSizeMax = maximum;
            label.enableAutoSizing = true;
        }

        internal static float Width(TMP_Text label) =>
            Mathf.Ceil(label.GetPreferredValues(label.text, Mathf.Infinity, Mathf.Infinity).x);
    }
}
