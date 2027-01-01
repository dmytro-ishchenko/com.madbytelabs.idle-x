#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MadByteLabs.Localization;
using TMPro;
using UI.Controller;
using UI.Popup;
using UI.Popup.Info;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UI
{
    // Probe rendered strings, including labels populated from data rather than LocalizedText.
    // Keep the probe synchronous so no simulation tick can see a temporary translation.
    internal static class LocalizationLayoutAudit
    {
        private const string Menu = "AFTER/Localization/";
        private const string Current = Menu + "Check current UI";
        private const string Stress = Menu + "Check UI with 30% longer text";
        private const string Extreme = Menu + "Check UI with 50% longer text";

        [MenuItem(Current, true), MenuItem(Stress, true), MenuItem(Extreme, true)]
        private static bool CanRun() => Application.isPlaying;

        [MenuItem(Current)]
        private static void CheckCurrent() => CheckScreen(0);

        [MenuItem(Stress)]
        private static void CheckExpanded() => CheckScreen(30);

        [MenuItem(Extreme)]
        private static void CheckExtreme() => CheckScreen(50);

        private static void CheckScreen(int percent)
        {
            var issues = new List<string>();
            int count = Check(Object.FindObjectsByType<TextMeshProUGUI>(), percent, issues);
            foreach (var issue in issues) Debug.LogWarning(issue);
            Debug.Log($"Localization UI check ({Loc.CurrentLanguage}, +{percent}%) checked {count} labels and found {issues.Count} issues.");
        }

        // Only duplicate letters. Tags, format arguments, whitespace and numeric data stay intact.
        private static readonly Regex Tokens = new(@"</?[a-zA-Z#][^>\r\n]*>|\{[^{}\r\n]*\}|\p{L}");

        internal static string Expand(string text, int percent)
        {
            int fraction = 50;
            return Tokens.Replace(text, match =>
            {
                if (match.Length != 1) return match.Value;
                fraction += percent;
                if (fraction < 100) return match.Value;
                fraction -= 100;
                return match.Value + match.Value;
            });
        }

        internal static int Check(IEnumerable<TMP_Text> candidates, int percent, List<string> issues)
        {
            Canvas.ForceUpdateCanvases();
            var labels = candidates.Where(label => Application.IsPlaying(label.gameObject) &&
                label.isActiveAndEnabled && label.canvas &&
                label.canvas.isActiveAndEnabled && label.canvasRenderer.GetInheritedAlpha() > .001f &&
                !string.IsNullOrWhiteSpace(label.text)).Distinct().ToArray();
            var originals = new Dictionary<TMP_Text, string>();
            try
            {
                if (percent > 0)
                {
                    foreach (var label in labels)
                    {
                        var expanded = Expand(label.text, percent);
                        if (expanded == label.text) continue;
                        originals.Add(label, label.text);
                        label.text = expanded;
                    }
                    Reflow(originals.Keys);
                }

                var districts = new List<Rect>();
                foreach (var label in labels)
                {
                    label.ForceMeshUpdate();
                    string reason = Problem(label);
                    if (label.GetComponentInParent<MapController>() && label.TryGetComponent<LocalizedText>(out _))
                    {
                        var badge = (RectTransform)label.transform.parent;
                        var area = new Rect((Vector2)badge.localPosition + badge.rect.min, badge.rect.size);
                        if (districts.Any(other => other.Overlaps(area))) reason ??= "district badges overlap";
                        districts.Add(area);
                    }
                    if (reason == null) continue;
                    var key = label.GetComponent<LocalizedText>()?.Key;
                    string path = label.name;
                    for (var parent = label.transform.parent; parent; parent = parent.parent)
                        path = parent.name + "/" + path;
                    if (key != null) path += $" ({key})";
                    var size = label.rectTransform.rect.size;
                    issues.Add($"[{Loc.CurrentLanguage} +{percent}%] {path} — {reason} " +
                        $"({size.x:0}×{size.y:0}, font {label.fontSize:0.#}) \"{label.text}\"");
                }
                return labels.Length;
            }
            finally
            {
                foreach (var pair in originals) pair.Key.text = pair.Value;
                if (originals.Count != 0) Reflow(originals.Keys);
            }
        }

        // These controls normally measure their strings explicitly when bound.
        private static void Reflow(IEnumerable<TMP_Text> labels)
        {
            var menus = new HashSet<MenuController>();
            var rows = new HashSet<InfoElement>();
            var resources = new HashSet<ResourceInfoPopup>();
            var protocols = new HashSet<RestorationPopup>();
            foreach (var label in labels)
            {
                if (label.GetComponentInParent<MenuController>() is { } menu) menus.Add(menu);
                if (label.GetComponentInParent<RestorationPopup>() is { } protocol) protocols.Add(protocol);
                if (label.GetComponentInParent<ResourceInfoPopup>() is { } resource) resources.Add(resource);
                if (label.GetComponentInParent<InfoElement>() is { } row) rows.Add(row);
            }
            foreach (var row in rows) row.FitAmount();
            foreach (var menu in menus) menu.FitLabels();
            foreach (var resource in resources) resource.FitMetrics();
            foreach (var protocol in protocols) protocol.FitContent();
            Canvas.ForceUpdateCanvases();
        }

        private static string Problem(TMP_Text label)
        {
            if (label.GetComponentInParent<PopupHeader>() is { } header && label == header.Title &&
                header.transform.Find("Close") is RectTransform close)
            {
                var rect = label.rectTransform;
                float right = rect.TransformPoint(new Vector3(rect.rect.xMax, 0)).x;
                float left = close.TransformPoint(new Vector3(close.rect.xMin, 0)).x;
                if (right > left) return "title overlaps close target";
            }
            if (label.isTextTruncated) return "truncated";
            if (label.isTextOverflowing) return "overflow";
            // NoWrap can still draw outside the rectangle without setting TMP's overflow flag.
            var info = label.textInfo;
            float width = label.textWrappingMode == TextWrappingModes.NoWrap && !label.enableAutoSizing
                ? label.preferredWidth : label.GetRenderedValues(true).x;
            if (width > label.rectTransform.rect.width + 1) return "wider than text field";
            for (int i = 1; i < info.characterCount; i++)
            {
                var left = info.characterInfo[i - 1];
                var right = info.characterInfo[i];
                if (left.lineNumber != right.lineNumber && char.IsLetter(left.character) && char.IsLetter(right.character))
                    return "word split across lines";
            }
            return null;
        }
    }
}
#endif
