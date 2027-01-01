using Sound;
using System;
using Common.Pattern.BobbleEvent;
using UI.Controller;
using UI.Config;
using static UI.Controller.DialogueWidgets;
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
        private Vector2? m_tutorialRange;
        protected virtual bool UseResponsiveSizing => true;
        public Node Node { get; } = new();
        public event Action OnCloseRequest;

        internal static T CreatePanel<T>(Transform before, string name, float height) where T : BasePopup
        {
            var root = DialogueWidgets.Node(before.parent, name, 0, 0, 0, 0);
            root.SetSiblingIndex(before.GetSiblingIndex());
            root.gameObject.SetActive(false);
            root.anchorMax = Vector2.one;
            root.pivot = Vector2.one * .5f;
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.interactable = group.blocksRaycasts = false;
            var popup = root.gameObject.AddComponent<T>();
            var art = UIConfig.Instance.TutorialArtwork;
            var dimmer = Graphic(root, "Background", null, 0, 0, 0, 0);
            dimmer.rectTransform.anchorMax = Vector2.one;
            dimmer.rectTransform.pivot = Vector2.one * .5f;
            dimmer.color = new Color32(11, 8, 5, 140);
            var frame = Graphic(root, "Panel", art.Frame, 0, 0, 900, height);
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = true;
            var panel = frame.rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            var close = Graphic(panel, "Close", null, 764, height - 136, 120, 120);
            close.color = Color.clear;
            Graphic(close.transform, "Cross", art.Close, 36, 36, 48, 48).preserveAspect = true;
            popup.Configure(panel, art, Clickable(dimmer), Clickable(close));
            root.gameObject.SetActive(true);
            return popup;
        }

        protected static Button Clickable(Image plate)
        {
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            return button;
        }

        protected void Configure(RectTransform panel, PopupArtwork artwork, params Button[] closeButtons)
        {
            m_openContext = new OpenContext { RectTransform = panel, OpenDirection = Direction.Up };
            m_artwork = artwork;
            m_closeButtons = closeButtons;
        }

        protected void Awake()
        {
            m_canvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (UseResponsiveSizing)
            {
                PopupHeader.Attach(Panel);
                SectionHeader.AttachAll(Panel);
                if (Panel.Find("Actions") is RectTransform actions)
                    AdaptiveActions.Attach(actions);

                // Only direct panel actions, excluding list entries, tabs and nested confirmations.
                foreach (Transform child in Panel)
                    if (child.TryGetComponent<Button>(out _) && child.childCount == 1 &&
                        child.GetChild(0).TryGetComponent<TMPro.TMP_Text>(out var label))
                        UiTypography.ActionLabel(label);
            }
            foreach (var closeButton in m_closeButtons)
                closeButton.onClick.AddWithSound(RequestClose);
        }

        protected virtual void RequestClose() => OnCloseRequest?.Invoke();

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

        // Normalized to the safe area. Keep the space until close, even if a timed hint expires.
        internal void FitBelowTutorial(float bottom, float top)
        {
            var range = new Vector2(bottom, top);
            if (!IsActive || top <= bottom || m_tutorialRange == range) return;
            m_tutorialRange = range;
            ApplyResponsiveSize();
        }

        private void SetPanelAnchor(float y)
        {
            // The entry tween owns anchoredPosition. Move its origin instead of changing its destination.
            if (Panel.anchorMin.y == y && Panel.anchorMax.y == y) return;
            Panel.anchorMin = new Vector2(Panel.anchorMin.x, y);
            Panel.anchorMax = new Vector2(Panel.anchorMax.x, y);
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
            if (m_tutorialRange is Vector2 range && panel.rect.height > 0 && viewport.rect.height > 0)
            {
                float height = panel.rect.height / viewport.rect.height;
                scale = Mathf.Min(scale, (range.y - range.x) / height);
                float half = height * scale * .5f;
                SetPanelAnchor(Mathf.Clamp(.5f, range.x + half, range.y - half));
            }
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
            if (!enable && m_tutorialRange.HasValue)
            {
                m_tutorialRange = null;
                SetPanelAnchor(.5f);
            }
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
