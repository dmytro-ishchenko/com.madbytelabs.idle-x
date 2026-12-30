using MadByteLabs.Localization;
using System;
using Data;
using Data.Enum;
using Data.Model;
using GameEnvironment.Controller;
using TMPro;
using UI.Config;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace UI.Controller
{
    internal static class WorkBadge
    {
        internal static Image CreateImage(Transform parent, string name, Sprite sprite, float width, float height,
            float x = 0, float y = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            var image = go.GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.rectTransform.anchoredPosition = new Vector2(x, y);
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.raycastTarget = false;
            return image;
        }

        internal static RectTransform CreateButton(Transform parent, string name, float width, float height, Action open)
        {
            var frame = CreateImage(parent, name, UIConfig.Instance.StatusFrame, width, height);
            frame.type = Image.Type.Sliced;
            frame.preserveAspect = false;
            frame.raycastTarget = true;
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.onClick.AddListener(() => open());
            return frame.rectTransform;
        }

        internal static TMP_Text Label(Transform parent, string name, float width, float x, float y)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = parent.gameObject.layer;
            var label = go.GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.anchoredPosition = new Vector2(x, y);
            label.rectTransform.sizeDelta = new Vector2(width, 52);
            label.font = UIConfig.Instance.WorkFont;
            label.fontSize = 36;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.color = WorkDisplay.Cream;
            return label;
        }
    }

    internal sealed class WorkHud
    {
        internal RectTransform Root { get; }
        private IApplicationData m_data;
        private Action m_open;
        private readonly TMP_Text m_crews;
        private readonly TMP_Text m_waiting;
        private readonly Image m_clock;
        private readonly Image m_divider;
        private readonly Image m_tool;
        private (int active, int crews, int waiting, int capacity) m_counts;

        internal WorkHud(RectTransform safeArea, Transform menu)
        {
            Root = WorkBadge.CreateButton(safeArea, "WorkQueueHud", 270, 82, () => m_open());
            Root.SetSiblingIndex(menu.GetSiblingIndex());
            Root.anchorMin = Root.anchorMax = Root.pivot = Vector2.one;
            var config = UIConfig.Instance;
            m_tool = WorkBadge.CreateImage(Root, "Crews", config.WorkIcon(ConstructionJobKind.Build), 52, 52);
            m_crews = WorkBadge.Label(Root, "Busy", 74, 0, 0);
            m_divider = WorkBadge.CreateImage(Root, "Divider", null, 2, 40);
            m_divider.color = new Color32(127, 109, 81, 255);
            m_clock = WorkBadge.CreateImage(Root, "Clock", config.WorkClock, 38, 38, 32);
            m_waiting = WorkBadge.Label(Root, "Waiting", 72, 87, 0);
            m_waiting.color = WorkDisplay.Gold;
        }

        // The shared UI scene can outlive a session. Rebind both state and navigation.
        internal void Bind(IApplicationData data, Action open)
        {
            m_data = data;
            m_open = open;
            Refresh();
        }

        internal void Refresh(bool force = false)
        {
            var counts = (m_data.ActiveJobs.Count, m_data.CrewCount, m_data.QueuedJobs.Count, m_data.QueueCapacity);
            if (!force && counts == m_counts)
                return;
            m_counts = counts;
            bool queue = m_counts.capacity > 0 || m_counts.waiting > 0;
            Root.sizeDelta = new Vector2(queue ? 270 : 148, 82);
            m_tool.rectTransform.anchoredPosition = new Vector2(queue ? -96 : -36, 0);
            m_crews.rectTransform.anchoredPosition = new Vector2(queue ? -40 : 23, 0);
            m_crews.text = Loc.Get(LocKeys.Construction.WorkerCount, m_counts.active, m_counts.crews);
            m_clock.enabled = m_divider.enabled = m_waiting.enabled = queue;
            m_waiting.text = Loc.Get(LocKeys.Construction.WorkerCount, m_counts.waiting, m_counts.capacity);
        }

        internal void Position(RectTransform resources)
        {
            var parent = (RectTransform)Root.parent;
            var edge = parent.InverseTransformPoint(resources.TransformPoint(new Vector3(0, resources.rect.yMin)));
            float scale = Mathf.Min(1, Mathf.Min(parent.rect.width / 1080f, parent.rect.height / 1920f));
            Root.localScale = new Vector3(scale, scale, 1);
            Root.anchoredPosition = new Vector2(-32 * scale, edge.y - parent.rect.yMax - 12 * scale);
        }
    }

    internal sealed class WorkMarker
    {
        private readonly PlaceHolder m_anchor;
        private readonly RectTransform m_root;
        private readonly TMP_Text m_label;
        private readonly Image m_icon;
        private readonly RectTransform m_track;
        private readonly RectTransform m_fill;
        private ConstructionJob m_job;
        private int m_position;
        private string m_language;
        private long m_seconds = -1;

        internal WorkMarker(Transform parent, PlaceHolder anchor, Action open)
        {
            m_anchor = anchor;
            m_root = WorkBadge.CreateButton(parent, "WorkStatus_" + anchor.Id, 168, 72, open);
            m_icon = WorkBadge.CreateImage(m_root, "Operation", null, 48, 48);
            m_icon.preserveAspect = true;
            m_label = WorkBadge.Label(m_root, "Remaining", 100, 24, 5);
            var track = WorkBadge.CreateImage(m_root, "Progress", null, 140, 6, 0, -23);
            track.color = new Color32(98, 85, 67, 255);
            m_track = track.rectTransform;
            var fill = WorkBadge.CreateImage(m_track, "Fill", null, 0, 0);
            fill.color = WorkDisplay.Gold;
            m_fill = fill.rectTransform;
            m_fill.anchorMin = Vector2.zero;
            Hide();
        }

        internal void Bind(IApplicationData data)
        {
            if (m_language != Loc.CurrentLanguage)
            {
                m_language = Loc.CurrentLanguage;
                m_position = 0;
                m_seconds = -1;
            }

            for (int i = 0; i < data.QueuedJobs.Count; i++)
            {
                var job = data.QueuedJobs[i];
                if (job.PlotId != m_anchor.Id)
                    continue;
                if (m_job != job)
                {
                    m_job = job;
                    m_icon.sprite = UIConfig.Instance.WorkIcon(job.Kind);
                    m_icon.rectTransform.anchoredPosition = new Vector2(-28, 0);
                    m_root.sizeDelta = new Vector2(128, 66);
                    m_track.gameObject.SetActive(false);
                    m_label.color = WorkDisplay.Gold;
                    m_label.rectTransform.anchoredPosition = new Vector2(22, 0);
                }
                if (m_position != i + 1)
                {
                    m_position = i + 1;
                    m_label.text = Loc.Get(LocKeys.Construction.QueuePosition, m_position);
                }
                return;
            }

            foreach (var job in data.ActiveJobs)
            {
                if (job.PlotId != m_anchor.Id)
                    continue;
                m_job = job;
                m_icon.sprite = UIConfig.Instance.WorkIcon(job.Kind);
                m_track.gameObject.SetActive(true);
                m_label.color = WorkDisplay.Cream;
                return;
            }
        }

        internal void Update(Camera camera, Rect safe, float scale, RectTransform hud, long now)
        {
            if (!m_anchor || m_job == null)
            {
                Hide();
                return;
            }

            if (m_job.State == ConstructionJobState.Active)
            {
                long seconds = WorkDisplay.Seconds(m_job, now);
                if (m_seconds != seconds)
                {
                    m_seconds = seconds;
                    float width = seconds >= 3600 ? 232 : 170;
                    m_root.sizeDelta = new Vector2(width, 72);
                    m_icon.rectTransform.anchoredPosition = new Vector2(34 - width / 2, 5);
                    m_label.rectTransform.anchoredPosition = new Vector2(24, 5);
                    m_label.rectTransform.sizeDelta = new Vector2(width - 60, 52);
                    m_label.text = WorkDisplay.Clock(seconds);
                    m_track.sizeDelta = new Vector2(width - 32, 6);
                }
                m_fill.anchorMax = new Vector2((float)m_job.Progress(now), 1);
            }

            var screen = camera.WorldToScreenPoint(m_anchor.transform.position);
            float half = m_root.sizeDelta.x * scale * .5f;
            if (screen.z <= 0 || screen.x < safe.xMin || screen.x > safe.xMax || screen.y < safe.yMin)
            {
                Hide();
                return;
            }
            float x = Mathf.Clamp(screen.x, safe.xMin + half, safe.xMax - half);
            if (x + half >= hud.TransformPoint(hud.rect.min).x)
                safe.yMax = Mathf.Min(safe.yMax, hud.TransformPoint(hud.rect.min).y);
            float offset = (m_anchor.Type == PlaceHolderType.Core ? 12 : 8) * camera.pixelHeight / (2 * camera.orthographicSize);
            float y = Mathf.Min(screen.y + offset, safe.yMax - 44 * scale);
            if (y < screen.y)
            {
                Hide();
                return;
            }
            m_root.localScale = Vector3.one * (scale / m_root.parent.lossyScale.x);
            m_root.position = new Vector3(x, y);
            if (!m_root.gameObject.activeSelf)
                m_root.gameObject.SetActive(true);
        }

        internal void Hide() => m_root.gameObject.SetActive(false);

        internal void Remove()
        {
            Hide();
            Object.Destroy(m_root.gameObject);
        }
    }
}
