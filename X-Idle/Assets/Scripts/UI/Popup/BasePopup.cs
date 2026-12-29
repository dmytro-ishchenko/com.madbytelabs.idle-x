using Sound;
using System;
using Common.Pattern.BobbleEvent;
using UI.Controller;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using UI.Event.Context;

namespace UI.Popup
{
    internal class BasePopup : MonoBehaviour, IPopup, IMonoNode
    {
        [SerializeField] private OpenContext m_openContext;
        [SerializeField] protected ContentSizer resizer;
        [SerializeField] private PopupArtwork m_artwork;

        protected PopupArtwork Artwork => m_artwork;
        protected Sprite PopupSprite(Sprite source) => m_artwork != null ? m_artwork.Resolve(source) : source;
        [SerializeField] private Button[] m_closeButtons;
        private CanvasGroup m_canvasGroup;
        private Vector2 m_targetPosition = Vector2.zero;
        protected virtual bool UseResponsiveSizing => true;
        public Node Node { get; } = new();
        public event Action OnCloseRequest;

        protected void Configure(RectTransform panel, PopupArtwork artwork, params Button[] closeButtons)
        {
            m_openContext = new OpenContext { RectTransform = panel, OpenDirection = Direction.Up };
            m_artwork = artwork;
            m_closeButtons = closeButtons;
        }

        protected void Awake()
        {
            m_canvasGroup = gameObject.GetComponent<CanvasGroup>();
            foreach (var closeButton in m_closeButtons)
                closeButton.onClick.AddWithSound(() => { OnCloseRequest?.Invoke(); });
        }

        public bool IsActive => m_canvasGroup.interactable;
        internal RectTransform Panel => m_openContext.RectTransform;
        internal Vector2 RestingPosition => m_targetPosition;

        public virtual void Show(IShowPopupContext context, Action complete = null)
        {
            PrepareLayout();
            ShowPopup(complete);
        }

        protected void PrepareLayout()
        {
            if (m_targetPosition == Vector2.zero)
                m_targetPosition = m_openContext.RectTransform.anchoredPosition;

            // Dynamic popup content must be laid out before measuring its frame.
            Canvas.ForceUpdateCanvases();
            ApplyResponsiveSize();
        }

        protected void LateUpdate()
        {
            if (m_canvasGroup != null && IsActive)
                ApplyResponsiveSize();
        }

        private void ApplyResponsiveSize()
        {
            if (!UseResponsiveSizing || m_openContext.RectTransform == null)
                return;

            RectTransform panel = m_openContext.RectTransform;
            // All modal roots stretch to the shared safe area in the UI scene.
            if (panel.parent is not RectTransform viewport)
                return;

            float scale = CalculateResponsiveScale(viewport.rect.size, panel.rect.size);
            Vector3 targetScale = new Vector3(scale, scale, 1f);
            if (panel.localScale != targetScale)
                panel.localScale = targetScale;
        }

        private static float CalculateResponsiveScale(Vector2 viewport, Vector2 panel)
        {
            if (viewport.x <= 0f || viewport.y <= 0f || panel.x <= 0f || panel.y <= 0f)
                return 1f;

            float aspect = viewport.x / viewport.y;
            const float phoneAspect = 9f / 16f;
            const float tabletAspect = 3f / 4f;
            const float maxHeightFraction = 0.85f;

            // District Info's frame is the shared width for every modal.
            float widthFraction = Mathf.Lerp(0.85f, 0.63f,
                Mathf.InverseLerp(phoneAspect, tabletAspect, aspect));

            return Mathf.Min(viewport.x * widthFraction / panel.x,
                viewport.y * maxHeightFraction / panel.y);
        }

        public virtual void Close(Action complete = null)
        {
            if (IsActive)
            {
                SoundSystem.Instance.PlaySoundEffect(SoundType.Close);
                ClosePopup(complete);
            }
        }

        public void CloseImmediately()
        {
            m_openContext.RectTransform.DOKill();
            ClearPopup();
            m_openContext.RectTransform.anchoredPosition = m_targetPosition;
            EnablePopup(false);
        }

        protected virtual void ClearPopup()
        {
        }


        private void ShowPopup(Action complete)
        {
            if (m_openContext.OpenDirection != Direction.None)
            {
                switch (m_openContext.OpenDirection)
                {
                    case Direction.Down:
                        m_openContext.RectTransform.anchoredPosition =
                            new Vector2(m_targetPosition.x, m_targetPosition.y + Screen.height);
                        break;
                    case Direction.Up:
                        m_openContext.RectTransform.anchoredPosition =
                            new Vector2(m_targetPosition.x, m_targetPosition.y - Screen.height);
                        break;
                    case Direction.Left:
                        m_openContext.RectTransform.anchoredPosition =
                            new Vector2(m_targetPosition.x + Screen.width, m_targetPosition.y);
                        break;
                    case Direction.Right:
                        m_openContext.RectTransform.anchoredPosition =
                            new Vector2(m_targetPosition.x - Screen.width, m_targetPosition.y);
                        break;
                }


                EnablePopup(true);
                m_openContext.RectTransform.DOAnchorPos(m_targetPosition, m_openContext.OpenTime)
                    .OnComplete(() => { complete?.Invoke(); });
            }
            else
            {
                EnablePopup(true);
                complete?.Invoke();
            }
        }

        private void ClosePopup(Action complete)
        {
            m_openContext.RectTransform.DOKill();
            if (m_openContext.OpenDirection != Direction.None)
            {
                Vector2 closePosition = Vector2.zero;

                switch (m_openContext.OpenDirection)
                {
                    case Direction.Down:
                        closePosition = new Vector2(m_openContext.RectTransform.anchoredPosition.x,
                            m_openContext.RectTransform.anchoredPosition.y + Screen.height);
                        break;
                    case Direction.Up:
                        closePosition = new Vector2(m_openContext.RectTransform.anchoredPosition.x,
                            m_openContext.RectTransform.anchoredPosition.y - Screen.height);
                        break;
                    case Direction.Left:
                        closePosition = new Vector2(m_openContext.RectTransform.anchoredPosition.x + Screen.width,
                            m_openContext.RectTransform.anchoredPosition.y);
                        break;
                    case Direction.Right:
                        closePosition = new Vector2(m_openContext.RectTransform.anchoredPosition.x - Screen.width,
                            m_openContext.RectTransform.anchoredPosition.y);
                        break;
                }

                m_openContext.RectTransform.DOAnchorPos(closePosition, m_openContext.OpenTime).OnComplete(() =>
                {
                    complete?.Invoke();
                    EnablePopup(false);
                    m_openContext.RectTransform.anchoredPosition = m_targetPosition;
                });
            }
            else
            {
                EnablePopup(false);
                complete?.Invoke();
            }
        }

        protected void EnablePopup(bool enable, bool interactable = true)
        {
            m_canvasGroup.alpha = enable ? 1 : 0;
            m_canvasGroup.blocksRaycasts = enable;
            m_canvasGroup.interactable = enable && interactable;
        }

        [Serializable]
        private class OpenContext
        {
            public RectTransform RectTransform;
            public float OpenTime = 0.3f;
            public Direction OpenDirection;
            public bool UseZoom;
        }

        private enum Direction
        {
            None,
            Left,
            Right,
            Up,
            Down,
        }
    }
}
