using Data.Enum;
using GameEnvironment.Controller;
using UI.Config;
using UnityEngine;
using Image = UnityEngine.UI.Image;

namespace UI.Controller
{
    internal sealed class BuildingStatusMarker
    {
        private const float Width = 60;
        private const float Height = 56;
        private const float UpgradeWidth = 36;
        private const float HeaderPadding = 8;
        private readonly PlaceHolder m_anchor;
        private readonly RectTransform m_root;
        private readonly Image m_status;
        private readonly Image m_buildPlus;
        private readonly GameObject m_upgrade;
        private readonly Vector2 m_plotOffset;

        internal bool IsPlot { get; }

        internal BuildingStatusMarker(Transform parent, PlaceHolder anchor, bool isPlot)
        {
            m_anchor = anchor;
            IsPlot = isPlot;
            var config = UIConfig.Instance;
            // Offsets from the plot centre in camera-space units for the 30-unit HQ and 20-unit lots.
            // Using the plot keeps antennas and towers from pushing the icon onto the next lot.
            m_plotOffset = anchor.Type == PlaceHolderType.Core ? new Vector2(8.5f, 14f) : new Vector2(6.5f, 10f);
            var frame = AddImage(parent, (isPlot ? "PlotStatus_" : "BuildingStatus_") + anchor.Id, config.StatusFrame, Width, Height);
            frame.type = Image.Type.Sliced;
            frame.preserveAspect = false;
            m_root = frame.rectTransform;
            m_status = AddImage(m_root, "Status", null, 40, 40);
            if (isPlot)
            {
                m_buildPlus = AddImage(m_root, "BuildPlus", config.BuildPlus, 20, 20);
                m_buildPlus.rectTransform.anchoredPosition = new Vector2(12, -11);
                Hide();
                return;
            }
            var arrow = AddImage(m_root, "UpgradeAvailable", config.UpgradeAvailable, 32, 32);
            arrow.rectTransform.anchoredPosition = new Vector2(20, 0);
            arrow.color = config.Condition90;
            m_upgrade = arrow.gameObject;
            m_upgrade.SetActive(false);
            Hide();
        }

        private static Image AddImage(Transform parent, string name, Sprite sprite, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            var image = go.GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        internal void SetPlot(bool locked, bool canBuild)
        {
            var config = UIConfig.Instance;
            m_status.sprite = locked ? config.PlotLock : config.BuildHammer;
            m_buildPlus.enabled = !locked;
            var tint = canBuild ? Color.white : new Color(.72f, .72f, .72f, .65f);
            m_status.color = locked ? Color.white : config.Condition100 * tint;
            m_buildPlus.color = config.Condition90 * tint;
        }

        internal void SetStatus(BuildingStatus status, bool canUpgrade)
        {
            var config = UIConfig.Instance;
            m_status.sprite = config.StatusIcon(status);
            m_status.color = status == BuildingStatus.MissingInput ? config.NegativeEffectColor : Color.white;
            if (m_upgrade.activeSelf == canUpgrade)
                return;

            m_upgrade.SetActive(canUpgrade);
            m_root.sizeDelta = new Vector2(canUpgrade ? Width + UpgradeWidth : Width, Height);
            m_status.rectTransform.anchoredPosition = canUpgrade ? new Vector2(-UpgradeWidth / 2, 0) : Vector2.zero;
        }

        internal void UpdatePosition(Camera camera, Rect safe, float scale)
        {
            var view = m_anchor ? m_anchor.View : null;
            if (!m_anchor || (IsPlot ? view != null :
                view == null || !view.GameObject || !view.GameObject.activeInHierarchy || view.IsUnderConstruction))
            {
                Hide();
                return;
            }

            var screen = camera.WorldToScreenPoint(m_anchor.transform.position);
            var offset = (IsPlot ? new Vector2(0, 5f) : m_plotOffset) * (camera.pixelHeight / (2f * camera.orthographicSize));
            // Pan with the building, even while only part of the marker is on screen.
            float x = screen.x + offset.x;
            float halfWidth = m_root.sizeDelta.x * scale / 2;
            if (screen.z <= 0 || screen.y < safe.yMin || x + halfWidth <= safe.xMin || x - halfWidth >= safe.xMax)
            {
                Hide();
                return;
            }

            float y = Mathf.Min(screen.y + offset.y, safe.yMax - (Height / 2 + HeaderPadding) * scale);
            if (IsPlot && y < screen.y + Height * scale)
            {
                Hide();
                return;
            }
            var position = new Vector3(x, y, 0);
            var size = Vector3.one * (scale / m_root.parent.lossyScale.x);
            if (m_root.localScale != size)
                m_root.localScale = size;
            if (m_root.position != position)
                m_root.position = position;
            if (!m_root.gameObject.activeSelf)
                m_root.gameObject.SetActive(true);
        }

        internal void Hide()
        {
            if (m_root.gameObject.activeSelf)
                m_root.gameObject.SetActive(false);
        }

        internal void Remove()
        {
            Hide();
            Object.Destroy(m_root.gameObject);
        }
    }
}
