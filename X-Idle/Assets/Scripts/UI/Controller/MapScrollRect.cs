using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace UI.Controller
{
    public sealed class MapScrollRect : ScrollRect
    {
        private const float MinimumHiddenMargin = 4f;
        private const float MinimumSwipeTravel = 96f;
        private const float MaximumSpringTravel = 48f;

        [SerializeField] private RectTransform m_artwork;

        [SerializeField, Min(0f), FormerlySerializedAs("m_maxLeftBorderDistance")]
        [Tooltip("Minimum amount of the left edge to keep outside the viewport, in canvas units.")]
        private float m_leftEdgeInset = 50f;

        [SerializeField, Min(0f), FormerlySerializedAs("m_maxRightBorderDistance")]
        [Tooltip("Minimum amount of the right edge to keep outside the viewport, in canvas units.")]
        private float m_rightEdgeInset = 50f;

        private float m_previousArtworkOverflow;
        private float m_horizontalLimit;
        private float m_verticalLimit;

        internal Vector2 EdgeInsets => new Vector2(m_leftEdgeInset, m_rightEdgeInset);

        public void ResizeToViewport()
        {
            var viewSize = viewport.rect.size;
            var insets = Vector2.Max(EdgeInsets, Vector2.one * MinimumHiddenMargin);
            var artworkRect = m_artwork.rect;
            var verticalScale = viewSize.y / artworkRect.height;
            var widthForSwipe = viewSize.x + insets.x + insets.y + MinimumSwipeTravel;
            var artworkScale = Mathf.Max(verticalScale, widthForSwipe / artworkRect.width);
            var artworkWidth = artworkRect.width * artworkScale;
            var artworkHeight = artworkRect.height * artworkScale;
            var overflow = artworkWidth - viewSize.x;
            var oldArtworkPosition = content.anchoredPosition.x + m_artwork.anchoredPosition.x;
            var fraction = m_previousArtworkOverflow > 0f
                ? Mathf.Clamp01(0.5f - oldArtworkPosition / m_previousArtworkOverflow)
                : 0.5f;

            m_horizontalLimit = Mathf.Max(0f, (overflow - insets.x - insets.y) * 0.5f);
            var springTravel = Mathf.Min(MaximumSpringTravel, m_horizontalLimit * 0.5f);
            var halfRestingTravel = m_horizontalLimit - springTravel;
            var verticalFraction = m_verticalLimit > 0f
                ? Mathf.Clamp(content.anchoredPosition.y / m_verticalLimit, -1f, 1f)
                : 0f;
            m_verticalLimit = Mathf.Max(0f, (artworkHeight - viewSize.y) * 0.5f);
            vertical = m_verticalLimit > 0.01f;

            // The artwork and its district controls share a uniform scale at every aspect ratio.
            var artworkOffset = (insets.y - insets.x) * 0.5f;
            content.sizeDelta = new Vector2(viewSize.x + 2f * halfRestingTravel, artworkHeight);
            m_artwork.localScale = new Vector3(artworkScale, artworkScale, 1f);
            m_artwork.anchoredPosition = new Vector2(artworkOffset, 0f);
            StopMovement();
            var restingPosition = Mathf.Clamp((0.5f - fraction) * overflow - artworkOffset,
                -halfRestingTravel, halfRestingTravel);
            content.anchoredPosition = new Vector2(restingPosition, verticalFraction * m_verticalLimit);
            m_previousArtworkOverflow = overflow;
        }

        protected override void SetContentAnchoredPosition(Vector2 position)
        {
            if (horizontal && movementType == MovementType.Elastic && m_previousArtworkOverflow > 0f)
                position.x = Mathf.Clamp(position.x, -m_horizontalLimit, m_horizontalLimit);
            if (vertical && movementType == MovementType.Elastic)
                position.y = Mathf.Clamp(position.y, -m_verticalLimit, m_verticalLimit);

            base.SetContentAnchoredPosition(position);
        }
    }
}
