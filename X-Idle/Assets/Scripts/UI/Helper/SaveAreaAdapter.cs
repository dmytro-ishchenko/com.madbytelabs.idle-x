using UnityEngine;

namespace UI.Helper
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class SaveAreaAdapter : MonoBehaviour
    {
        [SerializeField] private bool m_adjustVertical = true;
        private RectTransform m_target;
        private RectTransform m_parentRect;
        private Canvas m_rootCanvas;
        private Vector2 m_originalPosition;
        private bool m_initialized;

        private void OnEnable()
        {
            m_target = GetComponent<RectTransform>();
            m_parentRect = m_target.parent as RectTransform;

            Canvas canvas = GetComponentInParent<Canvas>();
            m_rootCanvas = canvas != null ? canvas.rootCanvas : null;

            m_originalPosition = m_target.anchoredPosition;
            m_initialized = true;

            ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            if (!m_initialized || m_parentRect == null || m_rootCanvas == null)
                return;

            Rect safeArea = Screen.safeArea;

            if (safeArea.width <= 0f || safeArea.height <= 0f)
                return;


            // Convert screen pixels into parent UI coordinates.
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    m_parentRect, safeArea.min, null, out Vector2 safeMin) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    m_parentRect, safeArea.max, null, out Vector2 safeMax))
            {
                return;
            }

            Rect bounds = m_parentRect.rect;

            if (bounds.width <= 0f || bounds.height <= 0f ||
                safeMax.x <= bounds.xMin || safeMin.x >= bounds.xMax ||
                safeMax.y <= bounds.yMin || safeMin.y >= bounds.yMax)
            {
                return;
            }

            // Avoid adding padding already provided by the parent.

            float bottom = Mathf.Clamp(
                safeMin.y - bounds.yMin, 0f, bounds.height);
            float top = Mathf.Clamp(
                bounds.yMax - safeMax.y, 0f, bounds.height);

            Vector2 anchor = m_target.anchorMin + Vector2.Scale(
                m_target.anchorMax - m_target.anchorMin,
                m_target.pivot);

            Vector2 position = m_originalPosition;

            if (m_adjustVertical)
                position.y = Mathf.Lerp(bottom, -top, anchor.y);

            if (m_target.anchoredPosition != position)
                m_target.anchoredPosition = position;
        }
    }
}
