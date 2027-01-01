using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popup
{
    internal static class SectionHeader
    {
        internal static void AttachAll(RectTransform panel)
        {
            foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                var plate = label.transform.parent;
                if (!(plate.name == "Tab" && plate.parent.name == "Heading") &&
                    !(plate.name == "Chip" && plate.parent.name == "Tag")) continue;

                UiTypography.SingleLine(label, UiTypography.Section);
                label.alignment = TextAlignmentOptions.MidlineLeft;

                // Size the sliced plate to the translation, leaving the arrow tip clear.
                // Offline work sections cloned from this template inherit both components.
                var group = plate.gameObject.AddComponent<HorizontalLayoutGroup>();
                group.padding = new RectOffset(32, 56, 0, 0);
                group.childControlWidth = group.childControlHeight = true;
                plate.gameObject.AddComponent<ContentSizeFitter>().horizontalFit =
                    ContentSizeFitter.FitMode.PreferredSize;
            }
        }
    }
}
