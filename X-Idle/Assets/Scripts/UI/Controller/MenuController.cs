using MadByteLabs.Localization;
using Common.Pattern.BobbleEvent;
using Sound;
using UI.Config;
using UI.Enum;
using UI.Event;
using UI.Event.Context;
using UnityEngine;
using UnityEngine.UI;
using Node = Common.Pattern.BobbleEvent.Node;

namespace UI.Controller
{
    internal class MenuController : MonoBehaviour, IMonoNode
    {
        private const float ItemGap = 16f;
        private const float PanelPadding = 24f;
        private const float ToggleGap = 10f;
        internal const float HeaderGap = 28f;

        [SerializeField] private Toggle m_menuToggle;
        [SerializeField] private Sprite m_unreadCircle;
        [SerializeField] private GameObject m_menu;
        [SerializeField] private Button m_closeButton;
        [SerializeField] private GameObject m_menuGlyph;
        [SerializeField] private RectTransform m_menuPanel;
        [SerializeField] private RectTransform m_menuRows;
        [SerializeField] private MenuElementController[] m_menuElements;
        private float? m_toggleReferenceX;
        private RectTransform m_messageCenter;
        private GameObject m_unreadBadge;
        private TMPro.TMP_Text m_unreadLabel;
        private int m_unread = -1;

        internal void InvalidateUnread() => m_unread = -1;

        internal void SetUnread(int count)
        {
            if (m_unread == count)
                return;
            m_unread = count;
            m_unreadBadge.SetActive(count > 0);
            if (count > 0)
            {
                const int limit = 99;
                m_unreadLabel.text = count > limit ? Loc.Get(LocKeys.Journal.UnreadOverflow, limit) : count.ToString();
            }
        }

        public Node Node { get; } = new();

        internal bool IsOpen => m_menuToggle.isOn;
        internal Transform ToggleTarget => m_menuToggle.transform;
        internal RectTransform Panel => m_menuPanel;
        internal RectTransform Background => (RectTransform)m_closeButton.transform;

        internal MenuElementController GetItem(MenuElement type) =>
            System.Array.Find(m_menuElements, item => item.Type == type);

        private void Awake()
        {
            var items = new System.Collections.Generic.List<MenuElementController>(m_menuElements);
            int index = items.FindIndex(item => item.IsCityInfo);
            if (index >= 0)
            {
                items.Insert(index + 1, items[index].CreateBuildingsItem());
                items.Insert(index + 2, items[index].CreateBalanceItem());
            }
            CreateMessageCenter();
            m_menuElements = items.ToArray();
            foreach (var element in m_menuElements)
            {
                Node.AddChild(element.Node);
            }
            m_menuToggle.onValueChanged.AddListener(open =>
            {
                SoundSystem.Instance.PlaySoundEffect(SoundType.Open);
                SetMenuOpen(open);
            });
            m_closeButton.onClick.AddListener(() => m_menuToggle.isOn = false);
            SetMapMode(false);
            SetMenuOpen(m_menuToggle.isOn);
        }

        private void OnEnable()
        {
            Loc.LanguageChanged += ResizeMenu;
            ResizeMenu();
        }
        private void OnDisable() => Loc.LanguageChanged -= ResizeMenu;

        private void ResizeMenu()
        {
            foreach (var item in m_menuElements) item.RefreshLabel();
            FitLabels();
        }

        internal void FitLabels()
        {
            float width = 452;
            foreach (var item in m_menuElements)
                if (item.gameObject.activeSelf) width = Mathf.Max(width, item.RequiredWidth() + 12);
            foreach (var item in m_menuElements)
                ((RectTransform)item.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            m_menuPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + 2 * PanelPadding);
            PositionMenuPanel();
        }

        private void CreateMessageCenter()
        {
            var toggle = (RectTransform)m_menuToggle.transform;
            var menuFrame = (UnityEngine.UI.Image)m_menuToggle.targetGraphic;
            var frame = DialogueWidgets.Graphic(toggle.parent, "Button_MessageCenter", menuFrame.sprite,
                0, 0, toggle.rect.width, toggle.rect.height);
            frame.type = menuFrame.type;
            frame.pixelsPerUnitMultiplier = menuFrame.pixelsPerUnitMultiplier;
            frame.raycastTarget = true;
            m_messageCenter = frame.rectTransform;
            m_messageCenter.anchorMin = toggle.anchorMin;
            m_messageCenter.anchorMax = toggle.anchorMax;
            m_messageCenter.pivot = toggle.pivot;
            var button = frame.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = frame;
            button.onClick.AddWithSound(() =>
                Node.TriggerEvent(new ShowPopupEventArgs(new ShowEmptyContext(PopupType.Journal))));

            var envelope = WorkBadge.CreateImage(m_messageCenter, "Envelope", null, 44, 32);
            envelope.color = new Color32(235, 211, 177, 255);
            var ink = new Color32(53, 46, 32, 255);
            for (int side = -1; side <= 1; side += 2)
            {
                var fold = WorkBadge.CreateImage(envelope.transform, "Fold", null, 28, 4, side * 11, 4);
                fold.rectTransform.localRotation = Quaternion.Euler(0, 0, side * 35);
                fold.color = ink;
            }

            const float diameter = 46f;
            var badge = DialogueWidgets.Graphic(m_messageCenter, "JournalUnread", m_unreadCircle,
                -5, -5, diameter, diameter);
            badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = Vector2.one;
            badge.rectTransform.pivot = Vector2.one * .5f;
            badge.color = new Color32(255, 189, 79, 255);
            m_unreadBadge = badge.gameObject;
            m_unreadLabel = DialogueWidgets.Label(badge.transform, "Count", UIConfig.Instance.WorkFont,
                6, 0, diameter - 12, diameter, 24, ink);
            m_unreadLabel.alignment = TMPro.TextAlignmentOptions.Midline;
            SetUnread(0);
        }

        private void OnDestroy()
        {
            m_menuToggle.onValueChanged.RemoveAllListeners();
            m_closeButton.onClick.RemoveAllListeners();
        }

        public void HideMenu()
        {
            if (!m_menuToggle.isOn)
                return;

            m_menuToggle.SetIsOnWithoutNotify(false);
            SetMenuOpen(false);
        }

        private void SetMenuOpen(bool open)
        {
            m_menu.SetActive(open);
            m_menuGlyph.SetActive(!open);
        }

        public void SetMapMode(bool mapActive)
        {
            float height = 0;
            foreach (var element in m_menuElements)
            {
                bool visible = !mapActive || !element.IsCityMap;
                element.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                var row = (RectTransform)element.transform;
                row.anchoredPosition = new Vector2(0, -height - row.rect.height * 0.5f);
                height += row.rect.height + ItemGap;
            }

            height -= ItemGap;
            m_menuRows.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            m_menuPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + 2 * PanelPadding);
            ResizeMenu();
        }

        private void PositionMenuPanel()
        {
            var toggle = (RectTransform)m_menuToggle.transform;
            var scale = toggle.localScale;
            m_menuPanel.localScale = scale;
            m_menuPanel.anchoredPosition = new Vector2(
                toggle.anchoredPosition.x + (m_menuPanel.rect.width - toggle.rect.width) * scale.x * 0.5f,
                toggle.anchoredPosition.y - (toggle.rect.height * 0.5f + ToggleGap) * scale.y);
        }

        internal RectTransform ToggleRect => (RectTransform)m_menuToggle.transform;

        public void PositionToggleBelow(RectTransform divider)
        {
            var toggle = (RectTransform)m_menuToggle.transform;
            // Measure from the divider edge facing the map in the menu canvas's coordinate space.
            var parent = (RectTransform)toggle.parent;
            var dividerBottom = parent.InverseTransformPoint(
                divider.TransformPoint(new Vector3(0f, divider.rect.yMax))).y;
            // The divider follows the usable screen height on both canvases, even when the UI scales by width.
            var scale = parent.InverseTransformVector(divider.TransformVector(Vector3.up)).magnitude;
            m_toggleReferenceX ??= toggle.anchoredPosition.x;
            toggle.localScale = new Vector3(scale, scale, 1f);
            toggle.anchoredPosition = new Vector2(m_toggleReferenceX.Value * scale,
                dividerBottom - parent.rect.yMax - (toggle.rect.yMax + HeaderGap) * scale);
            if (m_messageCenter)
            {
                m_messageCenter.localScale = toggle.localScale;
                m_messageCenter.anchoredPosition = toggle.anchoredPosition +
                    Vector2.right * ((toggle.rect.width + ItemGap) * scale);
            }
            PositionMenuPanel();
        }
    }
}
