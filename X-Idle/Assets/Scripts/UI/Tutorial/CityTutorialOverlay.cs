using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using GameEnvironment.Controller;
using MadByteLabs.Tutorial;
using TMPro;
using UI.Config;
using UI.Controller;
using UI.Popup;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI.Tutorial
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TutorialController))]
    internal sealed class CityTutorialOverlay : MonoBehaviour, ITutorialPresenter
    {
        private const float Margin = 14f;
        private const float CardWidth = 382f;
        private const float CardHeight = 84f;
        private const float CompactHeight = 58f;
        private const float CompactGap = 5f;
        private const float SideGap = 8f;
        private const float PopupGap = 8f;
        private static readonly Color32 Ink = new(255, 242, 218, 255);
        private static readonly Color32 Body = new(245, 227, 198, 255);

        private readonly Vector3[] m_corners = new Vector3[4];
        private readonly Vector2[] m_plotCorners = new Vector2[4];
        private GameUIController m_ui;
        private TutorialController m_controller;
        private TutorialStep m_step;
        private Canvas m_canvas;
        internal bool IsVisible => m_canvas && m_canvas.gameObject.activeInHierarchy;
        private TutorialFocus m_focus;
        private RectTransform m_panel;
        private BasePopup m_popup;
        private RectTransform m_pointer;
        private RectTransform m_card;
        private RectTransform m_emblem;
        private UnityEngine.UI.Image m_icon;
        private TMP_Text m_title;
        private TMP_Text m_message;
        private UnityEngine.UI.Button m_skip;
        private Action m_dismissHint;
        private bool m_hasNext;
        private Sprite m_sprite;
        private Transform m_target;
        private ScrollRect m_scroll;
        private PlaceHolder m_plot;
        private Camera m_camera;
        private SpriteRenderer m_ground;
        private Sprite m_groundSprite;
        private GameObject m_building;
        private GameObject[] m_rubble;
        private float m_rise;
        private Vector3 m_roof;
        private bool m_waiting;
        private bool m_showPointer;
        private bool m_compact;
        private bool m_sideCard;
        private float m_cardWidth;

        private void Awake()
        {
            m_ui = GetComponent<GameUIController>();
            m_controller = GetComponent<TutorialController>();
        }

        // GameUIController positions the header earlier in the same render pass.
        private void OnEnable()
        {
            Canvas.preWillRenderCanvases += UpdateLayout;
            Loc.LanguageChanged += RefreshCard;
        }

        private void OnDisable()
        {
            Canvas.preWillRenderCanvases -= UpdateLayout;
            Loc.LanguageChanged -= RefreshCard;
            ClearGround();
            if (m_canvas)
            {
                m_canvas.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (m_canvas)
            {
                Destroy(m_canvas.gameObject);
            }
        }

        internal void SetContext(Sprite icon, BasePopup popup = null, RectTransform menu = null,
            bool showPointer = true)
        {
            m_showPointer = showPointer;
            m_popup = popup;
            m_panel = popup ? popup.Panel : menu;
            m_sprite = icon;
            if (m_step != null)
            {
                RefreshCard();
            }
        }

        internal void ShowHint(TutorialStep step, Action dismiss, bool hasNext = false)
        {
            m_hasNext = hasNext;
            m_dismissHint = dismiss;
            Show(step);
        }

        public void Show(TutorialStep step)
        {
            if (!m_canvas)
            {
                CreateView();
            }

            m_step = step;
            m_waiting = step.Id.EndsWith(".wait", StringComparison.Ordinal);
            m_canvas.gameObject.SetActive(isActiveAndEnabled);
            RefreshCard();
            UpdateLayout();
        }

        public void Hide()
        {
            ClearGround();
            m_step = null;
            m_dismissHint = null;
            if (m_canvas)
            {
                m_canvas.gameObject.SetActive(false);
            }
        }

        private void RefreshCard()
        {
            if (m_step == null)
                return;

            string Resolve(string key) => m_controller.ResolveText?.Invoke(key) ?? Loc.Get(key);
            m_title.text = Resolve(m_step.Message);
            m_message.text = Resolve(m_step.Message + "_body");
            m_icon.sprite = m_sprite;
            var action = m_dismissHint == null ? Loc.Get(K.Tutorial.Skip) : m_hasNext ? Loc.Get(K.Common.Next) : Loc.Get(K.Tutorial.Understood);
            ((TMP_Text)m_skip.targetGraphic).text = action;
            m_skip.gameObject.SetActive(!m_panel);
            m_cardWidth = 0;
        }

        private void CreateView()
        {
            var config = UIConfig.Instance;
            var artwork = config.TutorialArtwork;
            var root = new GameObject("Tutorial Overlay", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster));
            root.SetActive(false);
            // The persistent HUD can outlive both the map and the district scene.
            if (gameObject.scene.name == "DontDestroyOnLoad")
            {
                DontDestroyOnLoad(root);
            }
            else
            {
                SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            }

            m_canvas = root.GetComponent<Canvas>();
            m_canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            m_canvas.sortingOrder = 30000;
            m_canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 |
                AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

            m_focus = Element<TutorialFocus>(root.transform, "Focus");
            m_focus.rectTransform.anchorMax = Vector2.one;
            m_focus.rectTransform.offsetMin = m_focus.rectTransform.offsetMax = Vector2.zero;

            var arrow = Element<UnityEngine.UI.Image>(root.transform, "Pointer");
            arrow.sprite = config.TutorialArrow;
            arrow.preserveAspect = true;
            m_pointer = arrow.rectTransform;
            m_pointer.pivot = Vector2.one * .5f;
            var arrowShadow = arrow.gameObject.AddComponent<Shadow>();
            arrowShadow.effectColor = new Color32(13, 9, 5, 145);
            arrowShadow.effectDistance = new Vector2(0, -3);

            var panel = Element<UnityEngine.UI.Image>(root.transform, "Instruction");
            panel.sprite = config.TutorialCard;
            panel.type = UnityEngine.UI.Image.Type.Sliced;
            m_card = panel.rectTransform;
            var shadow = panel.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(11, 7, 6, 150);
            shadow.effectDistance = new Vector2(0, -4);

            var emblem = Element<UnityEngine.UI.Image>(m_card, "Emblem");
            emblem.sprite = config.TutorialCard;
            emblem.type = UnityEngine.UI.Image.Type.Sliced;
            emblem.pixelsPerUnitMultiplier = 1.4f;
            emblem.color = new Color32(255, 244, 216, 255);
            m_emblem = emblem.rectTransform;
            m_icon = Element<UnityEngine.UI.Image>(m_card, "Icon");
            m_icon.preserveAspect = true;
            m_title = Label(m_card, "Title", artwork.Number, Ink);
            m_message = Label(m_card, "Message", artwork.Body, Body);

            var skip = Label(m_card, "Skip", artwork.Body, Body);
            skip.raycastTarget = true;
            skip.textWrappingMode = TextWrappingModes.Normal;
            skip.alignment = TextAlignmentOptions.Center;
            m_skip = skip.gameObject.AddComponent<UnityEngine.UI.Button>();
            m_skip.targetGraphic = skip;
            var colors = m_skip.colors;
            colors.highlightedColor = new Color32(255, 205, 99, 255);
            colors.pressedColor = new Color32(255, 181, 48, 255);
            m_skip.colors = colors;
            m_skip.onClick.AddListener(() =>
            {
                if (m_dismissHint != null)
                    m_dismissHint();
                else
                    m_controller.Skip();
            });
        }

        private static T Element<T>(Transform parent, string name) where T : Graphic
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
            var element = gameObject.GetComponent<T>();
            var rect = element.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            element.raycastTarget = false;
            return element;
        }

        private static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, Color color)
        {
            var label = Element<TextMeshProUGUI>(parent, name);
            label.font = font;
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        private void UpdateLayout()
        {
            if (m_step == null || !m_canvas)
            {
                return;
            }

            LayoutOverlay(Screen.safeArea);
        }

        private void LayoutOverlay(Rect area)
        {
            if (area.width <= 0 || area.height <= 0)
            {
                return;
            }

            float scale = Mathf.Min(3f, Mathf.Min(area.width, area.height) / 410f);
            if (m_canvas.scaleFactor != scale)
            {
                m_canvas.scaleFactor = scale;
            }
            var safe = new Rect(area.position / scale, area.size / scale);
            var target = m_controller.FindTarget(m_step.Target);
            if (target != m_target)
            {
                ClearGround();
                m_target = target;
                m_scroll = target ? target.GetComponentInParent<ScrollRect>() : null;
                m_plot = target ? target.GetComponent<PlaceHolder>() : null;
                m_camera = m_plot ? Camera.main : null;
            }

            if (m_plot && m_camera)
                UpdateGround();

            // Fit the panel before projecting its moving target, so the highlight follows the same layout.
            if (m_popup)
                PositionPopupCard(safe, scale);

            Rect bounds = default;
            bool projected = target && Project(scale, out bounds);
            bool visible = projected && safe.Overlaps(bounds);
            m_focus.gameObject.SetActive(visible);
            m_pointer.gameObject.SetActive(visible && !m_waiting && m_showPointer);
            if (m_ground)
                m_ground.gameObject.SetActive(visible);
            if (visible && m_ground)
            {
                float pixelsPerUnit = m_camera.pixelHeight / (2f * m_camera.orthographicSize * scale);
                m_focus.SetRaisedPlot(m_plotCorners, m_rise * pixelsPerUnit, bounds.yMax);
                if (m_building)
                    m_ground.color = new Color(1, 1, 1, .87f + .13f * Mathf.Sin(Time.unscaledTime * 3.9f));
            }
            else if (visible)
            {
                m_focus.SetTarget(bounds, m_plot ? m_plotCorners : null, m_panel, m_waiting);
            }

            if (!m_popup)
                PositionCard(safe, bounds, scale, projected);
            if (m_pointer.gameObject.activeSelf)
                PositionArrow(safe, bounds);
        }

        private void ClearGround()
        {
            if (m_ground)
            {
                m_ground.gameObject.SetActive(false);
                Destroy(m_ground.gameObject);
            }
            // A district can unload the renderer before the persistent tutorial is hidden.
            if (m_groundSprite)
            {
                Destroy(m_groundSprite.texture);
                Destroy(m_groundSprite);
            }
            m_ground = null;
            m_groundSprite = null;
            m_building = null;
            m_rubble = null;
        }

        private void UpdateGround()
        {
            var building = m_plot.View?.GameObject;
            var rubble = m_plot.Rubble;
            if (ReferenceEquals(building, m_building) && rubble == m_rubble)
                return;

            ClearGround();
            if (!building && rubble == null)
                return;

            m_building = building;
            m_rubble = rubble;
            m_ground = TutorialFocus.CreateGround(m_plot.transform, m_plot.PlotBounds.size.x, building);
            m_groundSprite = m_ground.sprite;

            // The district camera pans and zooms at a fixed angle. Measure the mesh bounds once
            // in camera units, keeping the cutout close to each of the two rear plot edges.
            var up = m_camera.transform.up;
            var right = m_camera.transform.right;
            var plot = m_plot.PlotBounds;
            var back = plot.center + Vector3.Scale(plot.extents, new Vector3(Mathf.Sign(up.x), 0, Mathf.Sign(up.z)));
            var edgeX = Mathf.Abs(right.x) > .001f ? up - right * (up.x / right.x) : up;
            var edgeZ = Mathf.Abs(right.z) > .001f ? up - right * (up.z / right.z) : up;
            m_roof = back;
            m_rise = 0;
            void Measure(GameObject root)
            {
                foreach (var mesh in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!mesh.enabled || mesh.forceRenderingOff)
                        continue;
                    // Rotated cranes and antennas have much looser world-aligned bounds.
                    var box = mesh.localBounds;
                    var matrix = mesh.localToWorldMatrix;
                    for (int i = 0; i < 8; i++)
                    {
                        var point = matrix.MultiplyPoint3x4(new Vector3(
                            (i & 1) == 0 ? box.min.x : box.max.x,
                            (i & 2) == 0 ? box.min.y : box.max.y,
                            (i & 4) == 0 ? box.min.z : box.max.z));
                        if (Vector3.Dot(point - m_roof, up) > 0)
                            m_roof = point;
                        var delta = point - back;
                        m_rise = Mathf.Max(m_rise, Mathf.Max(Vector3.Dot(delta, edgeX), Vector3.Dot(delta, edgeZ)));
                    }
                }
            }

            if (building)
                Measure(building);
            else
                foreach (var group in rubble)
                    Measure(group);
        }

        private bool Project(float scale, out Rect bounds)
        {
            if (m_target is RectTransform rect)
            {
                bounds = ScreenBounds(rect, scale);
                if (m_scroll && m_scroll.viewport)
                {
                    var viewport = ScreenBounds(m_scroll.viewport, scale);
                    bounds = Rect.MinMaxRect(Mathf.Max(bounds.xMin, viewport.xMin),
                        Mathf.Max(bounds.yMin, viewport.yMin), Mathf.Min(bounds.xMax, viewport.xMax),
                        Mathf.Min(bounds.yMax, viewport.yMax));
                }

                return bounds.width > 0 && bounds.height > 0;
            }

            bounds = default;
            if (!m_plot || !m_camera || !m_camera.isActiveAndEnabled)
            {
                return false;
            }

            var plot = m_plot.PlotBounds;
            var x = Vector3.right * plot.extents.x;
            var z = Vector3.forward * plot.extents.z;
            m_corners[0] = plot.center - x - z;
            m_corners[1] = plot.center - x + z;
            m_corners[2] = plot.center + x + z;
            m_corners[3] = plot.center + x - z;
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            for (int i = 0; i < m_corners.Length; i++)
            {
                var point = m_camera.WorldToScreenPoint(m_corners[i]);
                if (point.z <= 0)
                {
                    return false;
                }

                m_plotCorners[i] = (Vector2)point / scale;
                min = Vector2.Min(min, m_plotCorners[i]);
                max = Vector2.Max(max, m_plotCorners[i]);
            }

            if (m_ground)
                max.y = Mathf.Max(max.y, m_camera.WorldToScreenPoint(m_roof).y / scale);
            bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        private Rect ScreenBounds(RectTransform rect, float scale)
        {
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            rect.GetWorldCorners(m_corners);
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            foreach (var corner in m_corners)
            {
                var point = RectTransformUtility.WorldToScreenPoint(camera, corner) / scale;
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private Rect CardArea(Rect safe, float scale)
        {
            var pixels = m_ui.TutorialCardArea(m_popup);
            var area = new Rect(pixels.position / scale, pixels.size / scale);
            area.yMin = Mathf.Max(area.yMin, safe.yMin);
            area.yMax = Mathf.Min(area.yMax, safe.yMax);

            return area;
        }

        private void PositionPopupCard(Rect safe, float scale)
        {
            var area = CardArea(safe, scale);
            // Queue instructions can span two lines. Reserve that height for the entire sequence.
            bool compact = !m_step.Id.StartsWith("work.", StringComparison.Ordinal);
            var size = FitHorizontalCard(area, compact, PopupGap);
            float y = area.yMax - PopupGap - size.y;
            m_card.anchoredPosition = new Vector2(area.center.x - size.x * .5f, y);

            m_popup.FitBelowTutorial(Mathf.InverseLerp(safe.yMin, safe.yMax, area.yMin + PopupGap),
                Mathf.InverseLerp(safe.yMin, safe.yMax, y - PopupGap));
        }

        private bool HeaderTarget => m_step.Id.StartsWith("work.", StringComparison.Ordinal) ||
            m_step.Id.StartsWith("protocol.", StringComparison.Ordinal);

        private void PositionCard(Rect safe, Rect target, float scale, bool projected)
        {
            var area = CardArea(safe, scale);

            // Prefer a full card below the HUD, then one above the bottom frame.
            // Menu hints also need to leave the open drawer accessible.
            var occupied = target;
            if (m_panel)
            {
                occupied = ScreenBounds(m_panel, scale);
            }
            else if (projected && !m_waiting && !HeaderTarget)
            {
                // Allow for the pointer and its bobbing motion above or below the plot.
                if (ArrowAbove(safe, target))
                    occupied.yMax += 52f;
                else
                    occupied.yMin -= 52f;
            }

            // CardArea already excludes header widgets. Rounding at the shared edge can look like overlap.
            bool blocked = (m_panel || (projected && !HeaderTarget)) && area.Overlaps(occupied);
            float upper = blocked ? area.yMax - occupied.yMax : area.height;
            float lower = blocked ? occupied.yMin - area.yMin : area.height;
            bool compact = Mathf.Max(upper, lower) < CardHeight + 2f * Margin;
            float gap = compact ? CompactGap : Margin;
            float height = compact ? CompactHeight : CardHeight;
            bool atTop = upper >= height + 2f * gap;
            if (!atTop && lower < height + 2f * gap)
            {
                float gutter = area.xMax - occupied.xMax;
                if (m_panel && gutter >= 94f)
                {
                    PositionSideCard(area, gutter);
                    return;
                }

                // A tall menu can fill both slots. Keep its highlighted control accessible.
                atTop = m_panel ? target.center.y < area.center.y : upper >= lower;
            }

            var size = FitHorizontalCard(area, compact, gap);
            float y = atTop ? area.yMax - gap - size.y : area.yMin + gap;
            m_card.anchoredPosition = new Vector2(area.center.x - size.x * .5f, y);
        }

        private Vector2 FitHorizontalCard(Rect area, bool compact, float gap)
        {
            float width = Mathf.Min(compact ? 350f : CardWidth, area.width - 2f * Margin);
            if (m_cardWidth != width || m_compact != compact || m_sideCard)
                LayoutCard(width, compact);
            return FitCard(area, gap);
        }

        private void PositionSideCard(Rect safe, float gutter)
        {
            float width = Mathf.Min(190f, gutter - 2f * SideGap);
            if (!m_sideCard || m_cardWidth != width)
            {
                m_sideCard = true;
                m_cardWidth = width;
                float textWidth = width - 16f;
                m_title.alignment = m_message.alignment = TextAlignmentOptions.Center;
                m_title.textWrappingMode = m_message.textWrappingMode = TextWrappingModes.Normal;
                SizeText(m_title, width < 120f ? 16f : 18f, 14f);
                SizeText(m_message, 14f, 12f);
                float titleHeight = Mathf.Ceil(m_title.GetPreferredValues(textWidth, 0).y) + 4f;
                float bodyHeight = Mathf.Ceil(m_message.GetPreferredValues(textWidth, 0).y) + 4f;
                float height = 78f + titleHeight + bodyHeight;
                m_card.sizeDelta = new Vector2(width, height);
                Place(m_emblem, width * .5f - 20f, height - 52f, 40f, 40f);
                Place(m_icon.rectTransform, width * .5f - 16f, height - 48f, 32f, 32f);
                Place(m_title.rectTransform, 8f, 14f + bodyHeight, textWidth, titleHeight);
                Place(m_message.rectTransform, 8f, 10f, textWidth, bodyHeight);
            }

            var size = FitCard(safe, SideGap);
            m_card.anchoredPosition = new Vector2(safe.xMax - (gutter + size.x) * .5f,
                safe.center.y - size.y * .5f);
        }

        private Vector2 FitCard(Rect area, float gap)
        {
            // A narrow side card can wrap to more lines than the space below the HUD allows.
            float scale = Mathf.Clamp01((area.height - 2f * gap) / m_card.sizeDelta.y);
            m_card.localScale = new Vector3(scale, scale, 1f);
            return m_card.sizeDelta * scale;
        }

        private void LayoutCard(float width, bool compact)
        {
            m_sideCard = false;
            m_title.alignment = m_message.alignment = TextAlignmentOptions.MidlineLeft;
            m_title.textWrappingMode = TextWrappingModes.NoWrap;
            m_message.textWrappingMode = compact ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
            m_compact = compact;
            m_cardWidth = width;
            float height = compact ? CompactHeight : CardHeight;
            float iconSize = compact ? 38f : 50f;
            float padding = compact ? 12f : 16f;
            float textLeft = padding + iconSize + 12f;
            float textWidth = width - textLeft - padding;
            float skipWidth = m_panel ? 0 : 92f;
            float center = height * .5f;
            m_card.sizeDelta = new Vector2(width, height);
            Place(m_emblem, padding, center - iconSize * .5f, iconSize, iconSize);
            Place(m_icon.rectTransform, padding + 5f, center - iconSize * .5f + 5f, iconSize - 10f, iconSize - 10f);
            SizeText(m_title, compact ? 18f : 22f, 13f);
            SizeText(m_message, compact ? 14f : 16f, 12f);
            bool twoLines = !compact && m_message.GetPreferredValues(textWidth, 0).y > 24f;
            Place(m_title.rectTransform, textLeft, center + (twoLines ? 8f : 0f), textWidth - skipWidth, compact ? 23f : 30f);
            Place(m_message.rectTransform, textLeft, twoLines ? 7f : center - (compact ? 22f : 27f),
                textWidth, twoLines ? 42f : compact ? 20f : 24f);
            var skip = (TMP_Text)m_skip.targetGraphic;
            SizeText(skip, 13.5f, 12f);
            Place(skip.rectTransform, width - 100f, height - 44f, 92f, 44f);
        }

        private static void SizeText(TMP_Text text, float maximum, float minimum)
        {
            text.fontSizeMin = minimum;
            text.fontSizeMax = maximum;
            text.fontSize = maximum;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private bool ArrowAbove(Rect safe, Rect target) =>
            target.yMax + 47f <= safe.yMax && !(m_plot && safe.height <= 460f && target.yMax > safe.yMax - 130f);

        private void PositionArrow(Rect safe, Rect target)
        {
            float motion = 2.5f * Mathf.Sin(Time.unscaledTime * 3.9f);
            // HUD targets sit directly below the resource strip.
            if (m_panel || HeaderTarget)
            {
                bool left = m_sideCard || target.xMin - safe.xMin >= 40f || target.center.x >= safe.center.x;
                float x = left ? target.xMin - 24f : target.xMax + 24f;
                m_pointer.sizeDelta = Vector2.one * 30f;
                m_pointer.localRotation = Quaternion.Euler(0, 0, left ? 90f : -90f);
                m_pointer.anchoredPosition = new Vector2(
                    Mathf.Clamp(x + (left ? motion : -motion), safe.xMin + 16f, safe.xMax - 16f),
                    Mathf.Clamp(target.center.y, safe.yMin + 16f, safe.yMax - 16f));
                return;
            }

            bool above = ArrowAbove(safe, target);
            float y = above ? target.yMax + 28f - motion : target.yMin - 28f + motion;
            m_pointer.sizeDelta = Vector2.one * 40f;
            m_pointer.localRotation = Quaternion.Euler(0, 0, above ? 0 : 180f);
            m_pointer.anchoredPosition = new Vector2(
                Mathf.Clamp(target.center.x, safe.xMin + 22f, safe.xMax - 22f),
                Mathf.Clamp(y, safe.yMin + 22f, safe.yMax - 22f));
        }
    }
}
