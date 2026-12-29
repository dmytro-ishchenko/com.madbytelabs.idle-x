using System.Collections.Generic;
using Common.Pattern.BobbleEvent;
using Data;
using Data.Enum;
using Data.Model;
using UI.Model;
using GameEnvironment.Controller;
using UnityEngine;

namespace UI.Controller
{
    public class PlaceholderViewController : MonoNode
    {
        [SerializeField] private PlaceHolderViewElement m_pointUnlocked;
        [SerializeField] private PlaceHolderViewElement m_pointLocked;
        [SerializeField] private PlaceHolderViewElement m_pointBlocked;
        [SerializeField] private Transform m_root;
        private Camera m_camera;
        private bool m_locked = true;
        private IApplicationData m_data;
        private RectTransform m_resources;
        private bool m_statusDirty;
        private RectTransform m_hud;
        internal RectTransform Restoration { get; set; }
        private System.Action m_openQueue;
        private readonly Dictionary<string, WorkMarker> m_work = new();
        private readonly Dictionary<string, PlaceHolder> m_worldPlots = new();
        private readonly Dictionary<string, BuildingStatusMarker> m_markers = new();

        private Dictionary<string, PlaceHolderViewModel> m_placeholderData = new();
        private Dictionary<string, Transform> m_placeholderTransforms = new();

        public void Pause()
        {
            m_locked = true;
            foreach (var work in m_work.Values)
                work.Hide();
            foreach (var marker in m_markers.Values)
                marker.Hide();
        }

        public void InitPlaceHoldersView(IReadOnlyDictionary<string, PlaceholderModel> userPlaceHolderData,
            IApplicationData applicationData, RectTransform resources, RectTransform hud, System.Action openQueue)
        {
            m_hud = hud;
            m_openQueue = openQueue;
            foreach (var work in m_work.Values)
                work.Remove();
            m_work.Clear();
            m_data = applicationData;
            m_resources = resources;
            m_camera = Camera.main;
            m_locked = true;
            foreach (var marker in m_markers.Values)
                marker.Remove();
            m_markers.Clear();
            m_worldPlots.Clear();
            InvalidateBuildingStatuses();
            foreach (var entry in m_placeholderData.Values)
            {
                Node.RemoveChild(entry.View.Node);
                entry.View.gameObject.SetActive(false);
                Destroy(entry.View.gameObject);
            }

            m_placeholderData.Clear();
            m_placeholderTransforms.Clear();

            foreach (var data in userPlaceHolderData)
            {
                if (data.Value.Transform == null)
                    continue;

                if (data.Value.Transform.GetComponentInParent<IWorldPlotController>() != null)
                {
                    // Districts own empty plot visuals and input. Keep the anchor across model replacements.
                    if (data.Value.Transform.TryGetComponent<PlaceHolder>(out var anchor))
                        m_worldPlots.Add(data.Key, anchor);
                    continue;
                }

                m_placeholderTransforms.Add(data.Key, data.Value.Transform);

                PlaceHolderViewElement view = null;

                switch (data.Value.Status)
                {
                    case PlaceHolderStatus.Blocked:
                        view = Instantiate(m_pointBlocked, m_pointUnlocked.transform);
                        break;
                    case PlaceHolderStatus.Locked:
                        view = Instantiate(m_pointLocked, m_pointUnlocked.transform);
                        break;
                    case PlaceHolderStatus.Unlocked:
                        view = Instantiate(m_pointUnlocked, m_pointUnlocked.transform);
                        break;
                }

                if (view != null)
                {
                    view.transform.SetParent(m_root);
                    view.transform.localScale = Vector3.one;
                    m_placeholderData.Add(data.Key, new PlaceHolderViewModel(data.Key, data.Value.Status, view, data.Value.Transform));
                    view.Init(data.Key, data.Value.Status);
                    Node.AddChild(view.Node);

                    view.gameObject.SetActive(true);
                }
            }

            m_locked = false;
        }

        internal void InvalidateBuildingStatuses() => m_statusDirty = true;

        private void RefreshBuildingStatuses()
        {
            m_statusDirty = false;
            if (m_worldPlots.Count == 0)
                return;

            var statuses = m_data.GetBuildingStatuses();
            bool? canBuild = null;
            foreach (var (id, anchor) in m_worldPlots)
            {
                if (!anchor || !m_data.UserPlaceHolderData.TryGetValue(id, out var plot) ||
                    (plot.Status == PlaceHolderStatus.Occupied && !statuses.ContainsKey(id)))
                {
                    if (m_work.Remove(id, out var stale))
                        stale.Remove();
                    if (m_markers.Remove(id, out var old))
                        old.Remove();
                    continue;
                }

                bool empty = plot.Status != PlaceHolderStatus.Occupied;
                if (m_markers.TryGetValue(id, out var marker) && marker.IsPlot != empty)
                {
                    marker.Remove();
                    marker = null;
                }
                if (marker == null)
                {
                    marker = new BuildingStatusMarker(m_root, anchor, empty);
                    m_markers[id] = marker;
                }
                if (!empty)
                    marker.SetStatus(statuses[id], m_data.CanUpgradeBuilding(id));
                if (m_data.IsPlotReserved(id))
                {
                    marker.Hide();
                    if (!m_work.TryGetValue(id, out var work))
                        m_work[id] = work = new WorkMarker(m_root, anchor, m_openQueue);
                    work.Bind(m_data);
                    continue;
                }

                if (m_work.Remove(id, out var finished))
                    finished.Remove();

                if (!empty)
                    continue;
                if (plot.Status == PlaceHolderStatus.Unlocked)
                    marker.SetPlot(false, canBuild ??= m_data.CanBuildAny());
                else
                    marker.SetPlot(true, false);
            }
        }

        private void LateUpdate()
        {
            if (m_locked || m_camera == null)
                return;

            // A transaction can emit multiple notifications before its building view is ready.
            if (m_statusDirty)
                RefreshBuildingStatuses();
            if (m_markers.Count > 0 && m_root.lossyScale.x > 0)
            {
                var safe = m_camera.targetTexture ? m_camera.pixelRect : Screen.safeArea;
                safe.yMax = Mathf.Min(safe.yMax, m_resources.TransformPoint(m_resources.rect.min).y);
                if (Restoration && Restoration.gameObject.activeInHierarchy)
                    safe.yMax = Mathf.Min(safe.yMax, Restoration.TransformPoint(Restoration.rect.min).y);
                const float markerScale = 1.25f;
                var scale = markerScale * Mathf.Min(m_camera.pixelWidth / 1080f, m_camera.pixelHeight / 1920f);
                foreach (var (id, marker) in m_markers)
                    if (!m_work.ContainsKey(id))
                        marker.UpdatePosition(m_camera, safe, scale);

                long now = m_data.UtcMilliseconds;
                foreach (var work in m_work.Values)
                    work.Update(m_camera, safe, scale, m_hud, now);
            }

            foreach (var data in m_placeholderData)
            {
                if (m_locked)
                    break;

                Vector3 viewportPosition = m_camera.WorldToViewportPoint(data.Value.TargetTransform.position);

                Vector3 screenPosition = m_camera.WorldToScreenPoint(data.Value.TargetTransform.position);
                bool isVisible = viewportPosition.z > 0f && Screen.safeArea.Contains(screenPosition);

                if (!isVisible)
                {
                    if (data.Value.View.gameObject.activeSelf)
                        data.Value.View.gameObject.SetActive(false);

                    continue;
                }

                if (!data.Value.View.gameObject.activeSelf)
                    data.Value.View.gameObject.SetActive(true);

                data.Value.View.transform.position = screenPosition;
            }
        }

        public void UpdatePlaceHoldersView(PlaceholderModel model)
        {
            if (m_worldPlots.ContainsKey(model.Id))
            {
                InvalidateBuildingStatuses();
                return;
            }

            if (m_locked || !m_placeholderTransforms.ContainsKey(model.Id))
                return;

            if (m_placeholderData.TryGetValue(model.Id, out PlaceHolderViewModel placeHolder))
            {
                switch (model.Status)
                {
                    case PlaceHolderStatus.Occupied:
                        Node.RemoveChild(placeHolder.View.Node);
                        Destroy(placeHolder.View.gameObject);
                        m_placeholderData.Remove(model.Id);
                        break;
                    case PlaceHolderStatus.Unlocked:
                        Node.RemoveChild(placeHolder.View.Node);
                        Destroy(placeHolder.View.gameObject);
                        ChangePlaceHolderView(m_pointUnlocked, placeHolder, model.Status);
                        break;
                    case PlaceHolderStatus.Blocked:
                        Node.RemoveChild(placeHolder.View.Node);
                        Destroy(placeHolder.View.gameObject);
                        ChangePlaceHolderView(m_pointBlocked, placeHolder, model.Status);
                        break;
                    case PlaceHolderStatus.Locked:
                        Node.RemoveChild(placeHolder.View.Node);
                        Destroy(placeHolder.View.gameObject);
                        ChangePlaceHolderView(m_pointLocked, placeHolder, model.Status);
                        break;
                }
            }
            else
            {
                AddPlaceHolderView(model.Status, model.Id);
            }

            m_locked = false;
        }

        void AddPlaceHolderView(PlaceHolderStatus status, string id)
        {
            PlaceHolderViewElement view = null;

            switch (status)
            {
                case PlaceHolderStatus.Blocked:
                    view = Instantiate(m_pointBlocked, m_pointUnlocked.transform);
                    break;
                case PlaceHolderStatus.Locked:
                    view = Instantiate(m_pointLocked, m_pointUnlocked.transform);
                    break;
                case PlaceHolderStatus.Unlocked:
                    view = Instantiate(m_pointUnlocked, m_pointUnlocked.transform);
                    break;
            }

            if (view != null)
            {
                view.transform.SetParent(m_root);
                view.transform.localScale = Vector3.one;
                m_placeholderData.Add(id, new PlaceHolderViewModel(id, status, view, m_placeholderTransforms[id]));
                view.Init(id, status);
                Node.AddChild(view.Node);

                view.gameObject.SetActive(true);
            }
        }

        void ChangePlaceHolderView(PlaceHolderViewElement source, PlaceHolderViewModel model, PlaceHolderStatus newStatus)
        {
            var view = Instantiate(source, m_pointUnlocked.transform);
            view.transform.SetParent(m_root);
            view.transform.localScale = Vector3.one;
            m_placeholderData[model.Id] = new PlaceHolderViewModel(model.Id, newStatus, view, m_placeholderData[model.Id].TargetTransform);
            view.Init(model.Id, newStatus);
            Node.AddChild(view.Node);

            view.gameObject.SetActive(true);
        }
    }
}
