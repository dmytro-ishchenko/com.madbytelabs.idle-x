using System;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using UI.Event;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UI.Controller
{
    internal class MapController : MonoBehaviour, IMapController
    {
        [SerializeField] private ScrollRect m_mapScroll;
        [SerializeField] private RectTransform m_bottomDivider;
        [SerializeField] private DistrictBlock[] m_districtBlocks;

        private Canvas m_canvas;
        private RectTransform m_canvasRect;
        private Func<DistrictName, bool> m_canEnter;
        private Rect m_lastSafeArea;
        private Vector2Int m_lastScreenSize;
        private Vector2 m_lastCanvasSize;
        private float m_previousOverflow;

        public Node Node { get; } = new();

        private void Awake()
        {
            m_canvas = GetComponent<Canvas>();
            m_canvasRect = (RectTransform)transform;
            m_canvas.enabled = false;

            var backdrop = new GameObject("Map Backdrop", typeof(RectTransform), typeof(Image));
            var backdropRect = (RectTransform)backdrop.transform;
            backdropRect.SetParent(transform, false);
            backdropRect.SetAsFirstSibling();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            var background = backdrop.GetComponent<Image>();
            background.color = new Color32(43, 48, 36, 255);
            background.raycastTarget = false;

            foreach (var element in m_districtBlocks)
                element.Bind(() => ShowSelectedDistrict(element.DistrictName));
        }

        public void Show(IBobbleDispatcher dispatcher, Func<DistrictName, bool> canEnter)
        {
            Node.SetDispatcher(dispatcher);
            m_canEnter = canEnter;
            foreach (var element in m_districtBlocks)
                element.Refresh(m_canEnter(element.DistrictName));

            m_canvas.enabled = true;
            UpdateMapLayout();
        }

        private void Update()
        {
            if (m_canvas.enabled)
                UpdateMapLayout();
        }

        private void UpdateMapLayout()
        {
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            var safeArea = Screen.safeArea;
            var canvasSize = m_canvasRect.rect.size;
            if (screenSize.x <= 0 || screenSize.y <= 0 || canvasSize.x <= 0 || canvasSize.y <= 0 ||
                safeArea.width <= 0 || safeArea.height <= 0 ||
                (safeArea == m_lastSafeArea && screenSize == m_lastScreenSize && canvasSize == m_lastCanvasSize))
                return;

            var bottom = Mathf.Max(safeArea.yMin / screenSize.y,
                (m_bottomDivider.anchoredPosition.y + m_bottomDivider.rect.yMax) / canvasSize.y);
            var top = safeArea.yMax / screenSize.y;
            if (bottom >= top)
                return;

            var content = m_mapScroll.content;
            var fraction = m_previousOverflow > 0
                ? Mathf.Clamp01(0.5f - content.anchoredPosition.x / m_previousOverflow)
                : 0.5f;

            var viewport = m_mapScroll.viewport;
            viewport.anchorMin = new Vector2(safeArea.xMin / screenSize.x, bottom);
            viewport.anchorMax = new Vector2(safeArea.xMax / screenSize.x, top);

            var viewportSize = viewport.rect.size;
            var squareSize = Mathf.Max(viewportSize.x, viewportSize.y);
            content.sizeDelta = new Vector2(squareSize, squareSize);
            m_previousOverflow = squareSize - viewportSize.x;
            m_mapScroll.StopMovement();
            content.anchoredPosition = new Vector2((0.5f - fraction) * m_previousOverflow, 0f);

            m_lastSafeArea = safeArea;
            m_lastScreenSize = screenSize;
            m_lastCanvasSize = canvasSize;
        }

        private void ShowSelectedDistrict(DistrictName districtName)
        {
            if (!m_canvas.enabled)
                return;

            foreach (var element in m_districtBlocks)
                element.SetSelected(element.DistrictName == districtName);

            Node.TriggerEvent(new OpenDistrictInfoEventArgs(districtName));
        }

        private void OnDestroy()
        {
            foreach (var element in m_districtBlocks)
                element.Unbind();
        }

        [Serializable]
        private class DistrictBlock
        {
            public DistrictName DistrictName;
            public Button Button;

            private Outline m_outline;
            private UnityAction m_onClick;

            public void Bind(UnityAction onClick)
            {
                m_onClick = onClick;
                Button.onClick.AddListener(m_onClick);
                m_outline = Button.gameObject.AddComponent<Outline>();
                m_outline.effectColor = new Color32(242, 206, 139, 255);
                m_outline.effectDistance = new Vector2(2f, -2f);
                m_outline.enabled = false;
            }

            public void Refresh(bool canEnter)
            {
                Button.image.color = canEnter
                    ? new Color32(204, 242, 218, 255)
                    : DistrictName == Data.Enum.DistrictName.Ironworks
                        ? new Color32(244, 201, 133, 255)
                        : new Color32(156, 156, 156, 255);
                SetSelected(false);
            }

            public void SetSelected(bool selected) => m_outline.enabled = selected;

            public void Unbind()
            {
                if (Button != null && m_onClick != null)
                    Button.onClick.RemoveListener(m_onClick);
            }
        }
    }
}
