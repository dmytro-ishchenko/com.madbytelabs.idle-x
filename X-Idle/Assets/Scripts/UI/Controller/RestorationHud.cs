using System;
using Data;
using Data.Enum;
using Data.Restoration;
using TMPro;
using UI.Config;
using UI.Enum;
using UI.Event.Context;
using UI.Popup;
using UnityEngine;
using UnityEngine.UI;
using static UI.Controller.DialogueWidgets;

namespace UI.Controller
{
    internal sealed class RestorationHud
    {
        private static readonly Color Gold = new Color32(255, 190, 72, 255);
        private const double TransitionSeconds = .22;
        private static readonly Vector2 ExpandedSize = new(652, 150);
        private static readonly Vector2 CompactSize = new(134, 134);
        private readonly PopupManager m_popups;
        private readonly RectTransform m_root, m_details, m_fill, m_token;
        private readonly Image m_icon, m_check;
        private readonly CanvasGroup m_detailGroup, m_tokenGroup;
        private double? m_transitionStart;
        private float m_progress;
        private readonly TMP_Text m_protocol, m_action, m_count, m_step;
        private IApplicationData m_data;
        private DistrictName? m_district;
        private RestorationStatus m_checkpoint;
        private bool m_folded, m_compact, m_dirty;
        internal RestorationView View { get; private set; }
        internal RectTransform Root => m_root;

        internal RestorationHud(RectTransform safe, Transform menu, PopupManager popups)
        {
            m_popups = popups;
            var config = UIConfig.Instance;
            var font = config.WorkFont;
            var frame = Graphic(safe, "RestorationHud", config.StatusFrame, 0, 0, ExpandedSize.x, ExpandedSize.y);
            frame.type = Image.Type.Sliced;
            m_root = frame.rectTransform;
            m_root.anchorMin = m_root.anchorMax = m_root.pivot = Vector2.up;
            m_root.SetSiblingIndex(menu.GetSiblingIndex());
            Click(frame, Open);
            m_icon = Graphic(m_root, "Emblem", null, 0, 0, 88, 88);
            m_icon.preserveAspect = true;

            m_token = Node(m_root, "Token", 0, 4, CompactSize.x, 38);
            m_tokenGroup = m_token.gameObject.AddComponent<CanvasGroup>();
            m_step = Label(m_token, "Step", font, 0, 0, CompactSize.x, 38, 34, Gold);
            m_step.alignment = TextAlignmentOptions.Midline;
            m_check = Graphic(m_token, "Ready", config.ProtocolCheck, 50, 2, 34, 34);
            m_check.preserveAspect = true;

            m_details = Node(m_root, "Details", 0, 0, 0, 0);
            m_details.anchorMax = Vector2.one;
            m_details.gameObject.AddComponent<RectMask2D>();
            m_detailGroup = m_details.gameObject.AddComponent<CanvasGroup>();
            m_protocol = Label(m_details, "Protocol", font, 124, 98, 408, 42, 34, Gold);
            m_action = Label(m_details, "Action", font, 124, 45, 408, 54, 46, WorkDisplay.Cream);
            m_action.fontSizeMin = 27;
            m_count = Label(m_details, "Count", font, 354, 8, 178, 40, 35, WorkDisplay.Cream);
            m_count.fontSizeMin = 20;
            m_count.alignment = TextAlignmentOptions.MidlineRight;
            var track = Graphic(m_details, "Track", null, 124, 24, 220, 8);
            track.color = new Color32(89, 72, 52, 255);
            var progress = Graphic(track.transform, "Progress", null, 0, 0, 0, 0);
            progress.color = Gold;
            m_fill = progress.rectTransform;

            var fold = Graphic(m_details, "Fold", null, 540, 0, 112, ExpandedSize.y);
            fold.color = Color.clear;
            Graphic(fold.transform, "Rule", null, 7, 27, 2, 96).color = new Color32(133, 105, 64, 150);
            var chevron = WorkBadge.CreateImage(fold.transform, "Chevron", config.MenuChevron, 32, 44);
            chevron.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            Click(fold, ToggleFold);
        }

        private static void Click(Image image, UnityEngine.Events.UnityAction action)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddWithSound(action);
        }

        internal void Bind(IApplicationData data, DistrictName? district, bool tutorial)
        {
            if (data != m_data) m_folded = false;
            m_data = data;
            m_district = district;
            m_forced = !district.HasValue || tutorial;
            SetCompact(m_forced || m_folded);
            Refresh();
        }

        internal void Invalidate() => m_dirty = true;

        internal void Tick()
        {
            if (m_dirty || m_data.Restoration != m_checkpoint) Refresh();
            if (m_transitionStart is double start)
            {
                float t = Mathf.Clamp01((float)((Time.unscaledTimeAsDouble - start) / TransitionSeconds));
                if (t >= 1) m_transitionStart = null;
                SetExpansion(m_compact ? 1 - t : t);
            }
        }

        internal void Refresh()
        {
            m_dirty = false;
            m_checkpoint = m_data.Restoration;
            var preview = m_data.GetRestorationPreview();
            View = preview == null ? null : new RestorationView(m_data, m_district, preview);
            m_root.gameObject.SetActive(View != null);
            if (View == null) return;
            m_protocol.text = View.Protocol;
            m_action.text = View.Task;
            m_count.text = View.Count;
            m_icon.sprite = View.Icon;
            m_fill.anchorMax = new Vector2(View.Fraction, 1);
            m_count.color = View.Ready ? Gold : WorkDisplay.Cream;
            m_step.text = $"{preview.Step:00}";
            m_step.gameObject.SetActive(!View.Ready);
            m_check.gameObject.SetActive(View.Ready);
        }

        private void ToggleFold()
        {
            m_folded = !m_folded;
            SetCompact(m_folded, animate: true);
        }

        private void Open()
        {
            if (m_popups.IsPopupOpen || m_data.AppStatus != AppStatus.Running) return;
            if ((m_folded || m_transitionStart.HasValue) && m_district.HasValue && !m_forced)
            {
                ToggleFold();
                return;
            }
            Refresh();
            if (View == null) return;
            m_popups.Restoration.Bind(this, m_data);
            m_popups.ShowPopup(new ShowEmptyContext(PopupType.Restoration));
        }

        private bool m_forced;

        internal void Position(RectTransform anchor, bool map, bool tutorial)
        {
            if (View == null) return;
            m_forced = map || tutorial;
            bool compact = m_forced || m_folded;
            if (m_compact != compact || (m_forced && m_transitionStart.HasValue))
                SetCompact(compact, animate: !compact);
            var parent = (RectTransform)m_root.parent;
            float scale = Mathf.Min(1, Mathf.Min(parent.rect.width / 1080f, parent.rect.height / 1920f));
            var edge = parent.InverseTransformPoint(anchor.TransformPoint(anchor.rect.min));
            m_root.localScale = new Vector3(scale, scale, 1);
            m_root.anchoredPosition = new Vector2(32 * scale, edge.y - parent.rect.yMax - 12 * scale);
        }

        private void SetCompact(bool compact, bool animate = false)
        {
            m_compact = compact;
            // Reverse from the last rendered point on the same 220 ms curve.
            float elapsed = compact ? 1 - m_progress : m_progress;
            m_transitionStart = animate ? Time.unscaledTimeAsDouble - elapsed * TransitionSeconds : null;
            SetExpansion(animate ? m_progress : compact ? 0 : 1);
        }

        private void SetExpansion(float progress)
        {
            m_progress = progress;
            bool moving = m_transitionStart.HasValue;
            m_details.gameObject.SetActive(!m_compact || moving);
            m_token.gameObject.SetActive(m_compact || moving);
            float amount = Mathf.SmoothStep(0, 1, progress);
            m_root.sizeDelta = Vector2.Lerp(CompactSize, ExpandedSize, amount);
            m_icon.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(23, 39), new Vector2(20, 31), amount);
            m_detailGroup.alpha = amount;
            m_tokenGroup.alpha = 1 - amount;
            m_detailGroup.blocksRaycasts = m_detailGroup.interactable = !moving && !m_compact;
        }
    }
}
