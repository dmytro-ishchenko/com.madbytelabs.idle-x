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
        private readonly PopupManager m_popups;
        private readonly RectTransform m_root, m_details, m_fill;
        private readonly Image m_icon, m_frame;
        private readonly TMP_Text m_protocol, m_action, m_count, m_token;
        private IApplicationData m_data;
        private DistrictName? m_district;
        private RestorationStatus m_checkpoint;
        private bool m_folded, m_compact, m_dirty;
        internal RestorationView View { get; private set; }
        internal RectTransform Root => m_root;

        internal RestorationHud(RectTransform safe, Transform menu, PopupManager popups)
        {
            m_popups = popups;
            var art = UIConfig.Instance.TutorialArtwork;
            m_frame = Graphic(safe, "RestorationHud", art.Frame, 0, 0, 652, 164);
            m_frame.type = Image.Type.Sliced;
            m_root = m_frame.rectTransform;
            m_root.anchorMin = m_root.anchorMax = m_root.pivot = Vector2.up;
            m_root.SetSiblingIndex(menu.GetSiblingIndex());
            Click(m_frame, Open);
            m_icon = Graphic(m_root, "Emblem", null, 17, 35, 100, 100);
            m_icon.preserveAspect = true;
            m_token = Label(m_root, "Token", art.Number, 12, 8, 110, 47, 36, Gold);
            m_token.alignment = TextAlignmentOptions.Midline;
            m_details = DialogueWidgets.Node(m_root, "Details", 0, 0, 652, 164);
            m_protocol = Label(m_details, "Protocol", art.Number, 128, 108, 390, 46, 34, Gold);
            m_action = Label(m_details, "Action", art.Number, 128, 54, 407, 59, 46, WorkDisplay.Cream);
            m_action.fontSizeMin = 27;
            m_count = Label(m_details, "Count", art.Number, 306, 13, 226, 46, 35, Gold);
            m_count.alignment = TextAlignmentOptions.MidlineRight;
            var line = Graphic(m_details, "Track", null, 128, 31, 174, 10);
            line.color = new Color32(89, 72, 52, 255);
            m_fill = Graphic(line.transform, "Progress", null, 0, 0, 0, 10).rectTransform;
            m_fill.GetComponent<Image>().color = Gold;
            var fold = Graphic(m_details, "Fold", null, 540, 8, 108, 148);
            fold.color = Color.clear;
            Graphic(fold.transform, "Rule", null, 7, 23, 2, 102).color = new Color32(133, 105, 64, 255);
            Label(fold.transform, "Arrow", art.Number, 14, 0, 84, 148, 64, Gold).text = "<";
            fold.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.Midline;
            Click(fold, () => { m_folded = true; SetCompact(true); });
            SetCompact(false);
        }

        private static void Click(Image image, UnityEngine.Events.UnityAction action)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddWithSound(action);
        }

        internal void Bind(IApplicationData data, DistrictName? district)
        {
            if (data != m_data) m_folded = false;
            m_data = data;
            m_district = district;
            Refresh();
        }

        internal void Invalidate() => m_dirty = true;

        internal void Tick()
        {
            if (m_dirty || m_data.Restoration != m_checkpoint) Refresh();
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
            m_fill.sizeDelta = new Vector2(174 * View.Fraction, 10);
            m_token.text = View.Ready ? "Ready" : $"{preview.Step:00}";
            m_action.color = View.Ready ? Gold : WorkDisplay.Cream;
            var art = UIConfig.Instance.TutorialArtwork;
            m_frame.sprite = View.Ready ? art.Level : art.Frame;
            m_token.color = View.Ready ? WorkDisplay.Cream : Gold;
        }

        private void Open()
        {
            if (m_popups.IsPopupOpen || m_data.AppStatus != AppStatus.Running) return;
            if (m_folded && m_district.HasValue && !m_forced)
            {
                m_folded = false;
                SetCompact(false);
                return;
            }
            Refresh();
            if (View == null) return;
            m_popups.Restoration.Bind(this, m_data);
            m_popups.ShowPopup(new ShowEmptyContext(PopupType.Restoration));
        }

        private bool m_forced;

        internal void Position(RectTransform anchor, bool map, bool tutorial, bool hidden)
        {
            if (View == null) return;
            m_forced = map || tutorial;
            if (m_root.gameObject.activeSelf == hidden) m_root.gameObject.SetActive(!hidden);
            if (hidden) return;
            if (m_compact != (m_forced || m_folded)) SetCompact(m_forced || m_folded);
            var parent = (RectTransform)m_root.parent;
            float scale = Mathf.Min(1, Mathf.Min(parent.rect.width / 1080f, parent.rect.height / 1920f));
            var edge = parent.InverseTransformPoint(anchor.TransformPoint(anchor.rect.min));
            m_root.localScale = new Vector3(scale, scale, 1);
            m_root.anchoredPosition = new Vector2(32 * scale, edge.y - parent.rect.yMax - 12 * scale);
        }

        private void SetCompact(bool compact)
        {
            m_compact = compact;
            m_details.gameObject.SetActive(!compact);
            m_token.gameObject.SetActive(compact);
            m_root.sizeDelta = compact ? new Vector2(134, 150) : new Vector2(652, 164);
            m_icon.rectTransform.anchoredPosition = compact ? new Vector2(17, 44) : new Vector2(17, 35);
        }
    }
}
