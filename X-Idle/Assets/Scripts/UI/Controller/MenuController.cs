using Common.Pattern.BobbleEvent;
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

        [SerializeField] private Toggle m_menuToggle;
        [SerializeField] private GameObject m_menu;
        [SerializeField] private Button m_closeButton;
        [SerializeField] private GameObject m_menuGlyph;
        [SerializeField] private RectTransform m_menuPanel;
        [SerializeField] private RectTransform m_menuRows;
        [SerializeField] private MenuElementController[] m_menuElements;
        private Vector2 m_defaultTogglePosition;
        private Vector3 m_defaultToggleScale;
        private bool m_toggleAlignedToMap;
        public Node Node { get; } = new();

        private void Awake()
        {
            foreach (var element in m_menuElements)
            {
                Node.AddChild(element.Node);
            }
            m_menuToggle.onValueChanged.AddListener(SetMenuOpen);
            m_closeButton.onClick.AddListener(HideMenu);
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
            m_menuToggle.isOn = false;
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
            if (!m_toggleAlignedToMap)
            {
                m_defaultTogglePosition = toggle.anchoredPosition;
                m_defaultToggleScale = toggle.localScale;
                m_toggleAlignedToMap = true;
            }

            // Measure from the divider edge facing the map in the menu canvas's coordinate space.
            var parent = (RectTransform)toggle.parent;
            var frame = divider.parent;
            var scale = parent.InverseTransformVector(frame.TransformVector(Vector3.one));
            var dividerBottom = parent.InverseTransformPoint(
                divider.TransformPoint(new Vector3(0f, divider.rect.yMax))).y;
            var topOffset = toggle.rect.yMax * m_defaultToggleScale.y * scale.y;
            toggle.localScale = Vector3.Scale(m_defaultToggleScale, new Vector3(scale.x, scale.y, 1f));
            toggle.anchoredPosition = new Vector2(m_defaultTogglePosition.x * scale.x,
                dividerBottom - parent.rect.yMax - topOffset);
            PositionMenuPanel();
        }

        public void RestoreToggleLayout()
        {
            if (!m_toggleAlignedToMap)
                return;

            var toggle = (RectTransform)m_menuToggle.transform;
            toggle.anchoredPosition = m_defaultTogglePosition;
            toggle.localScale = m_defaultToggleScale;
            m_toggleAlignedToMap = false;
            PositionMenuPanel();
        }
    }
}
