using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Controller
{
    internal static class DialogueWidgets
    {
        internal static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.layer = parent.gameObject.layer;
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        internal static Image Graphic(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            var image = Node(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        internal static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, float x, float y,
            float w, float h, float size, Color color)
        {
            var label = Node(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.color = color;
            label.richText = false;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize = size;
            label.fontSizeMin = size * .75f;
            return label;
        }
    }
}
