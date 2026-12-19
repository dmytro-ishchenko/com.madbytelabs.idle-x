using System;
using System.Collections.Generic;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using Data.Events;
using Data.Model;
using Data.Interface;
using GameEnvironment.Controller;
using GameEnvironment.Factory;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Decide who owns a gesture before CityCorePortraitPan reads it.
[DefaultExecutionOrder(-100)]
public sealed class CityCoreDistrict : MonoBehaviour, IWorldPlotController
{
    [Serializable]
    public sealed class Site
    {
        public PlaceHolder anchor;
        public GameObject yard;
        public GameObject vacant;
        public GameObject selection;
        public GameObject[] blocked;
        [NonSerialized] public Renderer[] renderers;
    }

    [Serializable]
    public struct BuildingArt
    {
        public GameObject source;
        public GameObject variant;
    }

    public BuildingArt[] art;
    public Site[] sites;
    public CityCorePortraitPan pan;
    public Node Node { get; } = new();
    public event Action OnSceneInitialized;
    public Func<bool> InputBlocked { get; set; }

    private readonly List<RaycastResult> hits = new();
    private Camera view;
    private UniversalRenderPipelineAsset pipeline;
    private float previousDistance;
    private int previousFrameRate;
    private bool ready, tracking, uiGesture;
    private Vector2 down;
    private float initialOffset;
    private Site selected;

    private void OnEnable()
    {
        view = pan.GetComponent<Camera>();
        if (Application.isMobilePlatform)
        {
            previousFrameRate = Application.targetFrameRate;
            var refresh = Mathf.CeilToInt((float)Screen.currentResolution.refreshRateRatio.value);
            Application.targetFrameRate = refresh > 0 ? refresh : 60;
        }
        pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline)
        {
            previousDistance = pipeline.shadowDistance;
            pipeline.shadowDistance = Mathf.Max(300f, previousDistance);
        }
    }

    private void OnDisable()
    {
        if (Application.isMobilePlatform) Application.targetFrameRate = previousFrameRate;
        if (pipeline) pipeline.shadowDistance = previousDistance;
        tracking = uiGesture = false;
    }

    private Site Find(string id) => Array.Find(sites, s => s.anchor.Id == id);
    public Transform GetPlaceholderTransform(string id) => Find(id)?.anchor.transform;

    public void ShowPlot(PlaceholderModel plot)
    {
        var site = Find(plot.Id);
        if (site == null) return;
        bool occupied = plot.Status == PlaceHolderStatus.Occupied;
        site.yard.SetActive(occupied);
        if (site.vacant) site.vacant.SetActive(plot.Status == PlaceHolderStatus.Unlocked);
        foreach (var item in site.blocked)
            item.SetActive(plot.Status == PlaceHolderStatus.Blocked || plot.Status == PlaceHolderStatus.Locked);
        if (site == selected) Select(null);
    }

    public void InitContent(DistrictName district, IList<BuildingModel> models, IEnvironmentFactory factory)
    {
        Select(null);
        foreach (var model in models)
            if (model.DistrictOwner == district) CreateBuilding(model, factory);
        ready = true;
        OnSceneInitialized?.Invoke();
    }

    public void CreateBuilding(BuildingModel model, IEnvironmentFactory factory)
    {
        var site = Find(model.Id);
        if (site == null) return;
        var anchor = site.anchor;
        if (anchor.View != null)
        {
            Node.RemoveChild(anchor.View.Node);
            anchor.RemoveContent();
        }
        site.renderers = null;
        // Empty lots also have a BuildingModel. Their appearance comes from the plot status.
        if (model.Template.BuildingContext.BuildingType == BuildingType.DestroyedBuilding) return;
        // Keep ChurchLane's material and visibility overrides on prefab variants.
        var artEntry = Array.Find(art, item => item.source == model.Template.View);
        IBuildingView building;
        if (artEntry.variant)
        {
            building = Instantiate(artEntry.variant, anchor.transform).GetComponent<IBuildingView>();
            building.Init(model);
        }
        else
            building = factory.GetView(model.DistrictOwner, model.Id, model.Template);
        anchor.AddContent(building);
        Node.AddChild(building.Node);
        site.renderers = building.GameObject.GetComponentsInChildren<MeshRenderer>();
    }

    private bool OverUI(Vector2 position)
    {
        var system = EventSystem.current;
        if (!system) return false;
        system.RaycastAll(new PointerEventData(system) { position = position }, hits);
        return hits.Count != 0;
    }

    private void Update()
    {
        bool blocked = !ready || InputBlocked?.Invoke() == true;
        pan.InputBlocked = blocked;
        if (blocked)
        {
            tracking = false;
            return;
        }
        if (selected != null) Select(null);
        var screen = Touchscreen.current;
        var finger = screen?.primaryTouch;
        bool touch = finger != null && (finger.press.isPressed || finger.press.wasReleasedThisFrame);
        var mouse = Mouse.current;
        if (!touch && mouse == null) return;
        var button = touch ? finger.press : mouse.leftButton;
        Vector2 position = touch ? finger.position.ReadValue() : mouse.position.ReadValue();
        if (button.wasPressedThisFrame)
        {
            uiGesture = OverUI(position);
            down = position;
            initialOffset = pan.Offset;
            tracking = !uiGesture;
        }
        pan.InputBlocked = uiGesture && button.isPressed;
        if (!tracking) return;
        if (touch)
        {
            int contacts = 0;
            foreach (var contact in screen.touches)
                if (contact.press.isPressed) contacts++;
            if (contacts > 1 || finger.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                tracking = false;
        }
        if (Vector2.Distance(position, down) > Mathf.Max(5, view.pixelHeight * .009f) ||
            Mathf.Abs(initialOffset - pan.Offset) > 1.2f) tracking = false;
        if (!tracking || !button.wasReleasedThisFrame) return;
        tracking = false;
        if (OverUI(position)) return;
        var hit = HitTest(view.ScreenPointToRay(position));
        if (hit == null) return;
        Select(hit);
        Node.TriggerEvent(new BuildingRequestEventArgs(hit.anchor.Id));
    }

    private void Select(Site site)
    {
        if (selected != null) selected.selection.SetActive(false);
        selected = site;
        if (site != null) site.selection.SetActive(true);
    }

    private Site HitTest(Ray ray)
    {
        Site hit = null;
        float nearest = float.PositiveInfinity;
        foreach (var site in sites)
        {
            float width = site.anchor.Type == PlaceHolderType.Core ? 30 : 20;
            var pad = new Bounds(site.anchor.transform.position, new Vector3(width, .15f, width));
            if (pad.IntersectRay(ray, out float distance) && distance < nearest)
            {
                hit = site;
                nearest = distance;
            }
            if (site.renderers == null) continue;
            foreach (var part in site.renderers)
            {
                if (!part.enabled || !part.bounds.IntersectRay(ray, out distance) || distance >= nearest) continue;
                nearest = distance;
                hit = site;
            }
        }
        return hit;
    }
}
