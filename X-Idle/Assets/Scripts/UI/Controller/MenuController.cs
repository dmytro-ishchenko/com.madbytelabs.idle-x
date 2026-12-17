using Common.Pattern.BobbleEvent;
using UnityEngine;
using UnityEngine.UI;
using Node = Common.Pattern.BobbleEvent.Node;

namespace UI.Controller
{
    internal class MenuController : MonoBehaviour, IMonoNode
    {
        [SerializeField] private Toggle m_menuToggle;
        [SerializeField] private GameObject m_menu;
        [SerializeField] private Button m_closeButton;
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
            m_menuToggle.onValueChanged.AddListener((value) => { m_menu.SetActive(value); });
            m_closeButton.onClick.AddListener(HideMenu);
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
        }

        public void RestoreToggleLayout()
        {
            if (!m_toggleAlignedToMap)
                return;

            var toggle = (RectTransform)m_menuToggle.transform;
            toggle.anchoredPosition = m_defaultTogglePosition;
            toggle.localScale = m_defaultToggleScale;
            m_toggleAlignedToMap = false;
        }
    }
}
