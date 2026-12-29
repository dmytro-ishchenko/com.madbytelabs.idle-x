using Data.Narrative;
using TMPro;
using UI.Config;
using UnityEngine;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;

namespace UI.Controller
{
    internal sealed class DialogueCardView
    {
        private const float Width = 1000f;
        private const float Height = 390f;
        private const float PortraitWidth = 350f;
        private const float Left = 352f;
        private static readonly Color32 Gold = new(255, 189, 79, 255);
        private static readonly Color32 Cream = new(252, 230, 196, 255);
        private readonly RectTransform m_safeArea;
        private readonly RectTransform m_root;
        private readonly CanvasGroup m_group;
        private readonly Image m_portrait;
        private readonly RectTransform m_frame;
        private readonly RectTransform m_tag;
        private readonly RectTransform m_close;
        private readonly TMP_Text m_name;
        private readonly TMP_Text m_role;
        private readonly TMP_Text m_message;
        private readonly RectTransform m_progress;
        private readonly GameObject m_pause;

        internal bool Held { get; private set; }
        internal bool Dismissed { get; private set; }

        internal DialogueCardView(RectTransform safeArea, Transform menu)
        {
            m_safeArea = safeArea;
            var config = UIConfig.Instance;
            var art = config.TutorialArtwork;
            m_root = Node(safeArea, "DialogueCard", 0, 0, Width, Height);
            m_root.anchorMin = m_root.anchorMax = m_root.pivot = new Vector2(.5f, 0);
            m_root.SetSiblingIndex(menu.GetSiblingIndex());
            m_group = m_root.gameObject.AddComponent<CanvasGroup>();

            var frame = Graphic(m_root, "Frame", config.TutorialCard, 0, 0, Width, 312);
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = true;
            m_frame = frame.rectTransform;
            var shadow = frame.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color32(18, 12, 7, 160);
            shadow.effectDistance = new Vector2(0, -6);

            var tag = Graphic(m_root, "Nameplate", art.Level, Left - 34, 302, 342, 82);
            tag.type = Image.Type.Sliced;
            m_tag = tag.rectTransform;
            tag.raycastTarget = true;
            m_name = Label(m_root, "Speaker", art.Number, Left, 306, 274, 78, 60, Gold);
            m_name.alignment = TextAlignmentOptions.Midline;
            m_role = Label(m_root, "Role", art.Number, Left, 222, 510, 68, 44, Gold);
            m_message = Label(m_root, "Message", art.Body, Left, 38, 602, 184, 44, Cream);
            m_message.alignment = TextAlignmentOptions.TopLeft;
            m_message.textWrappingMode = TextWrappingModes.Normal;
            m_message.fontSizeMin = 27;
            m_portrait = Graphic(m_root, "Portrait", null, 0, 0, PortraitWidth, Height);
            m_portrait.preserveAspect = true;

            var track = Graphic(m_root, "Time", null, Left, 24, 558, 4);
            track.color = new Color32(113, 88, 53, 255);
            var elapsed = Graphic(track.transform, "Remaining", null, 0, 0, 558, 4);
            elapsed.color = new Color32(223, 166, 66, 255);
            m_progress = elapsed.rectTransform;
            m_pause = Node(m_root, "Paused", 925, 24, 30, 26).gameObject;
            Graphic(m_pause.transform, "Left", null, 0, 0, 7, 26).color = Gold;
            Graphic(m_pause.transform, "Right", null, 15, 0, 7, 26).color = Gold;

            m_portrait.raycastTarget = true;
            var hold = m_root.gameObject.AddComponent<Button>();
            hold.targetGraphic = frame;
            hold.transition = UnityEngine.UI.Selectable.Transition.None;
            hold.onClick.AddListener(() =>
            {
                if (Dismissed) return;
                Held = !Held;
                m_pause.SetActive(Held);
            });

            var target = Graphic(m_root, "Close", null, 873, 186, 126, 126);
            m_close = target.rectTransform;
            target.color = Color.clear;
            target.raycastTarget = true;
            var cross = Graphic(target.transform, "Cross", art.Close, 39, 44, 48, 48);
            cross.preserveAspect = true;
            var close = target.gameObject.AddComponent<Button>();
            close.targetGraphic = cross;
            close.onClick.AddListener(() => Dismissed = true);
        }

        internal void Show(DialogueCard card)
        {
            Held = Dismissed = false;
            m_pause.SetActive(false);
            m_portrait.sprite = card.Portrait;
            m_name.text = card.Speaker;
            m_role.text = card.Role;
            m_message.text = card.Text;
            // A two-line reaction leaves more of the city visible than a full introduction.
            float trim = m_message.GetPreferredValues(card.Text, 602f, Mathf.Infinity).y <= 122f ? 48 : 0;
            m_frame.sizeDelta = new Vector2(Width, 312 - trim);
            m_tag.anchoredPosition = new Vector2(Left - 34, 302 - trim);
            m_name.rectTransform.anchoredPosition = new Vector2(Left, 306 - trim);
            m_role.rectTransform.anchoredPosition = new Vector2(Left, 222 - trim);
            m_close.anchoredPosition = new Vector2(Width - 126, 186 - trim);
            m_message.rectTransform.sizeDelta = new Vector2(602, 184 - trim);
            m_progress.localScale = Vector3.one;
            Enter(0);
        }

        internal void Hide() => m_root.gameObject.SetActive(false);

        internal void Enter(float elapsed)
        {
            Position(1 - Mathf.Pow(1 - Mathf.Clamp01(elapsed / .3f), 3));
            m_portrait.rectTransform.anchoredPosition =
                new Vector2(-92 * Mathf.Pow(1 - Mathf.Clamp01(elapsed / .35f), 3), 0);
        }

        internal void Read(float remaining)
        {
            Position(1);
            m_progress.localScale = new Vector3(remaining, 1, 1);
        }

        internal void Exit(float elapsed) => Position(1 - elapsed * elapsed);

        private void Position(float amount)
        {
            if (!m_root.gameObject.activeSelf)
                m_root.gameObject.SetActive(true);

            var size = m_safeArea.rect.size;
            float scale = Mathf.Min(size.x * .93f / Width, size.y * .25f / Height);
            m_root.localScale = new Vector3(scale, scale, 1);
            m_root.anchoredPosition = new Vector2(0, Mathf.Lerp(-Height, 42, amount) * scale);
            m_group.alpha = amount;
            m_group.blocksRaycasts = amount >= 1 && !Dismissed;
        }

        private static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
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

        private static Image Graphic(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            var image = Node(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, float x, float y,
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
