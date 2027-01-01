using Data.Enum;
using Data.Model;
using MadByteLabs.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using K = MadByteLabs.Localization.LocKeys;

namespace UI.Popup
{
    internal static class BuildingSummary
    {
        internal static void Bind(TMP_Text name, TMP_Text level, BuildingModel building) =>
            Bind(name, level, building.Template.BuildingContext.BuildingType, building.Level);

        internal static void Bind(TMP_Text name, TMP_Text level, BuildingType type, int current, bool preview = false)
        {
            name.text = UiNames.Building(type);
            level.text = preview ? Loc.Get(K.Common.Levels, current, current + 1) : Loc.Get(K.Common.Level, current);
            UiTypography.FitLine(name, 42, 56);
            UiTypography.FitLine(level, 38, 48);
            level.alignment = TextAlignmentOptions.Midline;

            // The visit confirmation also shows the district in a fixed, left-aligned column.
            if (!name.transform.parent.TryGetComponent<VerticalLayoutGroup>(out var column)) return;
            column.childAlignment = TextAnchor.MiddleCenter;
            column.spacing = 16;
            name.alignment = TextAlignmentOptions.Center;
            name.textWrappingMode = TextWrappingModes.Normal;
            var title = name.GetComponent<LayoutElement>();
            title.minHeight = 98;
            title.preferredHeight = -1;
            var badge = level.transform.parent.GetComponentInParent<LayoutElement>(true);
            badge.minHeight = badge.preferredHeight = 90;
        }
    }
}
