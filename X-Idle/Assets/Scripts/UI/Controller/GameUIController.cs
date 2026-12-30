using System.Collections.Generic;
using Common.Pattern.BobbleEvent;
using Data;
using Data.Model;
using Data.Enum;
using MadByteLabs.Localization;
using UI.Tutorial;
using UI.Popup;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UI.Controller
{
    internal class GameUIController : MonoBehaviour, IGameUIController
    {
        [SerializeField] private PopupManager m_popupManager;
        [SerializeField] private ResourcesViewController m_resourcesViewController;
        [SerializeField] private PlaceholderViewController m_placeholderView;
        [SerializeField] private MenuController m_menuController;
        [SerializeField] private RectTransform m_safeArea;
        [SerializeField] private RectTransform m_headerBackground;
        [SerializeField] private RectTransform m_topDivider;
        private CityTutorial m_tutorial;
        private RectTransform m_mapDivider;
        private WorkHud m_workHud;
        private RestorationHud m_restoration;
        private DialoguePresenter m_dialogue;
        private Rect m_lastSafeArea;
        private Vector2Int m_lastScreenSize;
        public Node Node { get; } = new();

        public PopupManager PopupManager => m_popupManager;

        public void BindTutorial(IApplicationData data, DistrictName? district, Transform cityTarget)
        {
            m_restoration ??= new RestorationHud(m_safeArea, m_menuController.transform, m_popupManager);
            if (!m_tutorial)
            {
                m_tutorial = gameObject.AddComponent<CityTutorial>();
                m_tutorial.Initialize(m_popupManager, m_menuController, m_resourcesViewController.ScrapTarget,
                    m_workHud.Root, m_restoration);
            }

            m_restoration.Bind(data, district);
            m_tutorial.Bind(data, district, cityTarget);
            m_placeholderView.Restoration = m_restoration.Root;
            m_dialogue ??= new DialoguePresenter(m_safeArea, m_menuController.transform);
            m_dialogue.Bind(data, district);
            m_popupManager.Journal.Data = data as Data.Narrative.IDialogueJournal;
        }

        public void SetMapMode(RectTransform mapDivider)
        {
            m_mapDivider = mapDivider;
            var mapActive = m_mapDivider != null;
            m_headerBackground.gameObject.SetActive(!mapActive);
            m_topDivider.gameObject.SetActive(!mapActive);
            m_menuController.SetMapMode(mapActive);
            m_workHud?.Root.gameObject.SetActive(!mapActive);
        }

        private void OnEnable()
        {
            Canvas.preWillRenderCanvases += UpdateHeaderLayout;
            Loc.LanguageChanged += RefreshLanguage;
            RefreshLanguage();
        }

        private void OnDisable()
        {
            Canvas.preWillRenderCanvases -= UpdateHeaderLayout;
            Loc.LanguageChanged -= RefreshLanguage;
        }

        private void RefreshLanguage()
        {
            m_dialogue?.RefreshLanguage();
            m_workHud?.Refresh(force: true);
            m_placeholderView.InvalidateBuildingStatuses();
            m_menuController.InvalidateUnread();
        }

        private void UpdateHeaderLayout()
        {
            if (m_mapDivider != null)
            {
                m_menuController.PositionToggleBelow(m_mapDivider);
                m_restoration?.Position(m_menuController.ToggleRect);
                return;
            }

            var safeArea = Rect.MinMaxRect(m_safeArea.anchorMin.x, m_safeArea.anchorMin.y,
                m_safeArea.anchorMax.x, m_safeArea.anchorMax.y);
            ApplyDistrictHeaderLayout(safeArea);
            m_menuController.PositionToggleBelow(m_topDivider);
            m_workHud?.Position((RectTransform)m_resourcesViewController.transform);
            m_restoration?.Position((RectTransform)m_resourcesViewController.transform);
        }

        internal Rect TutorialCardArea(bool popup)
        {
            var canvas = GetComponent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 LowerLeft(RectTransform rect) =>
                RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.min));

            // The map and district share a symmetric frame, including the lower inset.
            var divider = m_mapDivider ? m_mapDivider : m_topDivider;
            var min = LowerLeft(m_safeArea);
            var max = RectTransformUtility.WorldToScreenPoint(camera, m_safeArea.TransformPoint(m_safeArea.rect.max));
            float frameTop = LowerLeft(divider).y;
            min.y = Mathf.Max(min.y, canvas.pixelRect.yMax - frameTop);
            // A modal dims the HUD. Its hint can use the entire strip below the divider.
            if (popup)
                return Rect.MinMaxRect(min.x, min.y, max.x, Mathf.Min(max.y, frameTop));

            void ReserveHeader(RectTransform widget)
            {
                if (widget && widget.gameObject.activeInHierarchy)
                    max.y = Mathf.Min(max.y, LowerLeft(widget).y);
            }

            ReserveHeader(m_menuController.ToggleRect);
            ReserveHeader((RectTransform)m_resourcesViewController.transform);
            ReserveHeader(m_workHud?.Root);
            ReserveHeader(m_restoration?.Root);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void ApplyDistrictHeaderLayout(Rect safeArea)
        {
            var canvasSize = ((RectTransform)transform).rect.size;
            if (canvasSize.x <= 0f || canvasSize.y <= 0f)
                return;

            var (margin, scale) = MapController.CalculateFrameLayout(safeArea, canvasSize.y);
            var safeTop = (1f - safeArea.yMax) * canvasSize.y;
            var headerDepth = margin - safeTop;
            var dividerHeight = m_topDivider.rect.height * scale;
            var leftInset = -safeArea.xMin * canvasSize.x;
            var rightInset = (1f - safeArea.xMax) * canvasSize.x;

            m_topDivider.localScale = new Vector3(1f, scale, 1f);
            m_topDivider.anchoredPosition = new Vector2((leftInset + rightInset) * 0.5f,
                -headerDepth - dividerHeight * 0.5f);
            m_topDivider.sizeDelta = new Vector2(rightInset - leftInset, m_topDivider.sizeDelta.y);
            m_headerBackground.offsetMin = new Vector2(leftInset, -headerDepth - dividerHeight * 0.25f);
            m_headerBackground.offsetMax = new Vector2(rightInset, safeTop);

            var resources = (RectTransform)m_resourcesViewController.transform;
            // Limit resource cards by the available height as well as the width beside the menu.
            const float resourceScale = 0.8f;
            const float reservedWidth = 265f;
            var availableWidth = Mathf.Max(0f, safeArea.width * canvasSize.x - reservedWidth);
            var widthScale = availableWidth / resources.rect.width;
            var hudScale = Mathf.Min(resourceScale * Mathf.Min(1f, scale), widthScale);
            resources.localScale = new Vector3(hudScale, hudScale, 1f);
            resources.anchoredPosition = new Vector2(resources.anchoredPosition.x,
                -headerDepth - dividerHeight - MenuController.HeaderGap * scale);
        }

        private void Awake()
        {

            Node.AddChild(m_popupManager.Node);
            Node.AddChild(m_placeholderView.Node);
            Node.AddChild(m_resourcesViewController.Node);
            Node.AddChild(m_menuController.Node);

            m_popupManager.Bind(m_menuController);
            ApplySafeArea();
        }

        private void Update() => ApplySafeArea();

        private void LateUpdate()
        {
            m_restoration?.Tick();
            m_menuController.SetUnread(m_popupManager.Journal.Data?.UnreadCount ?? 0);
            if (m_tutorial && m_tutorial.IsVisible)
            {
                m_dialogue?.InterruptForTutorial();
                return;
            }

            var events = EventSystem.current;
            m_dialogue?.Tick(m_popupManager.IsPopupOpen || m_menuController.IsOpen ||
                !events || !events.isActiveAndEnabled, Time.unscaledDeltaTime);
        }

        private void ApplySafeArea()
        {
            var safeArea = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            if (screenSize.x <= 0 || screenSize.y <= 0 || safeArea.width <= 0 || safeArea.height <= 0 ||
                (safeArea == m_lastSafeArea && screenSize == m_lastScreenSize))
                return;

            SetSafeArea(new Rect(safeArea.position / (Vector2)screenSize, safeArea.size / (Vector2)screenSize));
            m_lastSafeArea = safeArea;
            m_lastScreenSize = screenSize;
        }

        private void SetSafeArea(Rect safeArea)
        {
            m_safeArea.anchorMin = safeArea.min;
            m_safeArea.anchorMax = safeArea.max;

            // Express the canvas edges relative to the safe area so only the dimmers extend past it.
            var min = -safeArea.min / safeArea.size;
            var max = (Vector2.one - safeArea.min) / safeArea.size;
            m_menuController.Background.anchorMin = min;
            m_menuController.Background.anchorMax = max;
            m_popupManager.SetBackgroundAnchors(min, max);
        }

        public void UpdateUserInfo(UserResources resources)
        {
            m_resourcesViewController.UpdateUserResources(resources);
            m_placeholderView.InvalidateBuildingStatuses();
            m_workHud?.Refresh();
            m_restoration?.Invalidate();
            if (m_tutorial)
            {
                m_tutorial.Invalidate();
            }
        }

        public void InitPlaceHoldersView(IReadOnlyDictionary<string, PlaceholderModel> userPlaceHolderData, IApplicationData data,
            System.Action openQueue)
        {
            m_workHud ??= new WorkHud(m_safeArea, m_menuController.transform);
            // The first scene sets its mode before the shared HUD is created.
            m_workHud.Root.gameObject.SetActive(m_mapDivider == null);
            m_workHud.Bind(data, openQueue);
            m_placeholderView.InitPlaceHoldersView(userPlaceHolderData, data,
                (RectTransform)m_resourcesViewController.transform, m_workHud.Root, openQueue);
        }

        public void UpdatePlaceHoldersView(PlaceholderModel model) => m_placeholderView.UpdatePlaceHoldersView(model);

        public void Pause()
        {
            m_dialogue?.Suspend();
            m_placeholderView.Pause();
            m_popupManager.CloseAllPopups();
            m_menuController.HideMenu();
        }

        public void ShowUserInfo()
        {
            m_resourcesViewController.gameObject.SetActive(true);
        }

        public void HideUserInfo()
        {
            m_resourcesViewController.gameObject.SetActive(false);
        }
    }
}
