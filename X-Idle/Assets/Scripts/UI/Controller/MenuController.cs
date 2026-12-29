using Common.Pattern.BobbleEvent;
using Sound;
using UI.Enum;
using UnityEngine;
using UnityEngine.UI;
using Node = Common.Pattern.BobbleEvent.Node;

namespace UI.Controller
{
    internal class MenuController : MonoBehaviour, IMonoNode
    {
        private const float RowGap = 16f;
        private const float PanelPadding = 24f;
        private const float ToggleGap = 10f;
        internal const float HeaderGap = 28f;

        [SerializeField] private Toggle m_menuToggle;
        [SerializeField] private GameObject m_menu;
        [SerializeField] private Button m_closeButton;
        [SerializeField] private GameObject m_menuGlyph;
        [SerializeField] private RectTransform m_menuPanel;
        [SerializeField] private RectTransform m_menuRows;
        [SerializeField] private MenuElementController[] m_menuElements;
        private float? m_toggleReferenceX;
        private GameObject m_unreadDot;
        private TMPro.TMP_Text m_journalLabel;
        private int m_unread = -1;

        internal void SetUnread(int count)
        {
            if (m_unread == count || !m_journalLabel)
                return;
            m_unread = count;
            m_unreadDot.SetActive(count > 0);
            m_journalLabel.text = count > 0 ? $"Journal ({Mathf.Min(count, 99)}{(count > 99 ? "+" : "")})" : "Journal";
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
                var journal = items[index].CreateJournalItem();
                items.Insert(index + 3, journal);
                m_journalLabel = journal.GetComponentInChildren<TMPro.TMP_Text>(true);
                var dot = DialogueWidgets.Graphic(ToggleTarget, "JournalUnread", null, -8, -8, 23, 23);
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.one;
                dot.rectTransform.pivot = Vector2.one * .5f;
                dot.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                dot.color = new Color32(255, 189, 79, 255);
                m_unreadDot = dot.gameObject;
                SetUnread(0);
            }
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
                height += row.rect.height + RowGap;
            }

            height -= RowGap;
            m_menuRows.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            m_menuPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + 2 * PanelPadding);
            PositionMenuPanel();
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
            PositionMenuPanel();
        }
    }
}
