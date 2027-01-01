using System;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using UI.Event;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UI.Controller
{
    internal class MapController : MonoBehaviour, IMapController
    {
        private const float FrameInset = 137.7f;
        private const float SafeAreaPadding = 32f;

        [SerializeField] private MapScrollRect m_mapScroll;
        [SerializeField] private RectTransform m_headerBackground;
        [SerializeField] private RectTransform m_footerBackground;
        [SerializeField] private RectTransform m_topDivider;
        [SerializeField] private RectTransform m_bottomDivider;
        [SerializeField] private Sprite m_availableDistrictSurface;
        [SerializeField] private Sprite m_lockedDistrictSurface;
        [SerializeField] private Sprite m_unavailableDistrictSurface;
        [SerializeField] private DistrictBlock[] m_districtBlocks;

        private Canvas m_canvas;
        private Func<DistrictName, bool> m_canEnter;
        private Rect m_lastSafeArea;
        private Vector2Int m_lastScreenSize;
        private Vector2 m_lastCanvasSize;
        private Vector2 m_lastEdgeInsets;

        public Node Node { get; } = new();
        public RectTransform TopDivider => m_topDivider;

        public Transform GetDistrictTarget(DistrictName district)
        {
            foreach (var block in m_districtBlocks)
            {
                if (block.DistrictName == district)
                {
                    return block.Button.transform;
                }
            }

            return null;
        }

        private void Awake()
        {
            m_canvas = GetComponent<Canvas>();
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
            background.color = new Color32(34, 31, 28, 255);
            background.raycastTarget = false;

            foreach (var element in m_districtBlocks)
                element.Bind(() => ShowSelectedDistrict(element.DistrictName));
        }

        public void Show(IBobbleDispatcher dispatcher, Func<DistrictName, bool> canEnter)
        {
            Node.SetDispatcher(dispatcher);
            m_canEnter = canEnter;
            foreach (var element in m_districtBlocks)
                element.Refresh(m_canEnter(element.DistrictName), m_availableDistrictSurface,
                    m_lockedDistrictSurface, m_unavailableDistrictSurface);

            m_canvas.enabled = true;
        }

        private void LateUpdate()
        {
            if (m_canvas.enabled)
                UpdateMapLayout();
        }

        private void UpdateMapLayout()
        {
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            var safeArea = Screen.safeArea;
            var canvasSize = ((RectTransform)transform).rect.size;
            var edgeInsets = m_mapScroll.EdgeInsets;
            if (screenSize.x <= 0 || screenSize.y <= 0 || canvasSize.x <= 0 || canvasSize.y <= 0 ||
                safeArea.width <= 0 || safeArea.height <= 0 ||
                (safeArea == m_lastSafeArea && screenSize == m_lastScreenSize && canvasSize == m_lastCanvasSize &&
                 edgeInsets == m_lastEdgeInsets))
                return;

            var normalizedSafeArea = new Rect(safeArea.position / (Vector2)screenSize,
                safeArea.size / (Vector2)screenSize);
            if (!ApplyViewportLayout(normalizedSafeArea))
                return;

            m_lastSafeArea = safeArea;
            m_lastScreenSize = screenSize;
            m_lastCanvasSize = canvasSize;
            m_lastEdgeInsets = edgeInsets;
        }

        private bool ApplyViewportLayout(Rect safeArea)
        {
            var viewport = m_mapScroll.viewport;
            var canvasSize = ((RectTransform)viewport.parent).rect.size;
            var (margin, frameScale) = CalculateFrameLayout(safeArea, canvasSize.y);
            var mapHeight = canvasSize.y - 2f * margin;
            if (mapHeight <= 0f)
                return false;

            var bottom = margin / canvasSize.y;
            viewport.anchorMin = new Vector2(0f, bottom);
            viewport.anchorMax = new Vector2(1f, 1f - bottom);
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;

            SetDivider(m_topDivider, margin, frameScale, -1f);
            SetDivider(m_bottomDivider, margin, frameScale, 1f);
            var backgroundDepth = margin + m_bottomDivider.rect.height * frameScale * 0.25f;
            m_headerBackground.offsetMin = new Vector2(0f, -backgroundDepth);
            m_headerBackground.offsetMax = Vector2.zero;
            m_footerBackground.offsetMin = Vector2.zero;
            m_footerBackground.offsetMax = new Vector2(0f, backgroundDepth);

            viewport.ForceUpdateRectTransforms();
            m_mapScroll.ResizeToViewport();
            return true;
        }

        internal static (float Margin, float Scale) CalculateFrameLayout(Rect safeArea, float canvasHeight)
        {
            const float referenceHeight = 1920f;
            var screenScale = canvasHeight / referenceHeight;
            var safeInset = Mathf.Max(safeArea.yMin, 1f - safeArea.yMax) * canvasHeight;
            // The frame already covers the safe area. Expand it only when the device needs more room.
            var margin = Mathf.Max(FrameInset * screenScale, safeInset + SafeAreaPadding * screenScale);
            var frameScale = (canvasHeight - 2f * margin) / (referenceHeight - 2f * FrameInset);
            return (margin, frameScale);
        }

        private static void SetDivider(RectTransform divider, float margin, float scale, float direction)
        {
            divider.anchorMin = new Vector2(0f, divider.anchorMin.y);
            divider.anchorMax = new Vector2(1f, divider.anchorMax.y);
            divider.localScale = new Vector3(1f, scale, 1f);
            divider.anchoredPosition = new Vector2(0f, direction * (margin + divider.rect.height * scale * 0.5f));
            divider.sizeDelta = new Vector2(0f, divider.sizeDelta.y);
        }

        private void ShowSelectedDistrict(DistrictName districtName)
        {
            if (!m_canvas.enabled)
                return;

            foreach (var element in m_districtBlocks)
                element.SetSelected(element.DistrictName == districtName);

            m_mapScroll.StopMovement();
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
            private TMP_Text m_label;
            private UnityAction m_onClick;
            private string m_lastText;

            private void FitLabel()
            {
                if (m_lastText == m_label.text) return;
                m_lastText = m_label.text;
                float width = Mathf.Clamp(UiTypography.Width(m_label) + 48, 200, 340);
                ((RectTransform)Button.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                m_label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width - 40);
            }

            public void Bind(UnityAction onClick)
            {
                m_onClick = onClick;
                Button.onClick.AddWithSound(m_onClick);
                m_label = Button.GetComponentInChildren<TMP_Text>();
                UiTypography.SingleLine(m_label, UiTypography.MapLabel);
                m_label.RegisterDirtyLayoutCallback(FitLabel);
                FitLabel();
                m_outline = Button.gameObject.AddComponent<Outline>();
                m_outline.effectColor = new Color32(242, 206, 139, 255);
                m_outline.effectDistance = new Vector2(2f, -2f);
                m_outline.enabled = false;
            }

            public void Refresh(bool canEnter, Sprite availableSurface, Sprite lockedSurface, Sprite unavailableSurface)
            {
                bool locked = !canEnter && DistrictName == Data.Enum.DistrictName.Ironworks;
                Button.image.sprite = canEnter ? availableSurface : locked ? lockedSurface : unavailableSurface;
                Button.image.color = Color.white;
                m_label.color = canEnter ? new Color32(235, 211, 177, 255)
                    : locked ? new Color32(243, 204, 133, 255) : new Color32(185, 166, 139, 255);
                SetSelected(false);
            }

            public void SetSelected(bool selected) => m_outline.enabled = selected;

            public void Unbind()
            {
                if (m_label) m_label.UnregisterDirtyLayoutCallback(FitLabel);
                if (Button != null && m_onClick != null)
                    Button.onClick.RemoveListener(m_onClick);
            }
        }
    }
}
