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

using Site = CityCoreDistrict.Site;
using BuildingArt = CityCoreDistrict.BuildingArt;

// Keep each scene's serialized references on the original component.
// Both districts use the same world-space selection and building lifecycle.
public abstract class HybridDistrict : MonoBehaviour, IWorldPlotController
{
    protected abstract BuildingArt[] Art { get; }
    protected abstract Site[] Sites { get; }
    protected abstract Camera PanCamera { get; }
    protected abstract float PanOffset { get; }
    protected abstract void SetPan(float offset);
    protected abstract float ClampPan(float offset);
    [SerializeField, Min(0)] private float focusDuration = .5f;

    public async System.Threading.Tasks.Task<bool> FocusBuilding(string id, Func<bool> cancelled)
    {
        var site = Find(id);
        if (site == null || cancelled()) return false;
        Select(null);
        var point = site.anchor.transform.position;
        if (site.renderers is { Length: > 0 })
        {
            var bounds = site.renderers[0].bounds;
            foreach (var part in site.renderers) bounds.Encapsulate(part.bounds);
            point = bounds.center;
        }

        var cameraTransform = PanCamera.transform;
        float start = PanOffset;
        SetPan(start);
        float end = ClampPan(start + Vector3.Dot(point - cameraTransform.position, cameraTransform.right));
        float elapsed = 0;
        while (elapsed < focusDuration && !Mathf.Approximately(start, end))
        {
            await Awaitable.NextFrameAsync();
            if (!this || cancelled()) return false;
            elapsed += Time.unscaledDeltaTime;
            SetPan(Mathf.SmoothStep(start, end, elapsed / focusDuration));
        }
        SetPan(end);
        return true;
    }
    protected abstract void BlockPan(bool blocked);

    public Node Node { get; } = new();
    public event Action OnSceneInitialized;
    public Func<bool> InputBlocked { get; set; }

    private readonly List<RaycastResult> hits = new();
    private Camera view;
    private bool ready, tracking, uiGesture;
    private Vector2 down;
    private float initialOffset;
    private Site selected;

    protected void OnEnable()
    {
        view = PanCamera;
        BlockPan(true);
        DistrictRenderSettings.Acquire();
    }

    protected void OnDisable()
    {
        DistrictRenderSettings.Release();
        tracking = uiGesture = false;
        BlockPan(true);
    }

    private Site Find(string id) => Array.Find(Sites, s => s.anchor.Id == id);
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
        // Reuse the district variants, including their material and visibility overrides.
        var artEntry = Array.Find(Art, item => item.source == model.Template.View);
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

    protected void Update()
    {
        bool blocked = !ready || InputBlocked?.Invoke() == true;
        BlockPan(blocked);
        if (blocked)
        {
            tracking = uiGesture = false;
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
            initialOffset = PanOffset;
            tracking = !uiGesture;
        }
        BlockPan(uiGesture && button.isPressed);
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
            Mathf.Abs(initialOffset - PanOffset) > 1.2f) tracking = false;
        if (!tracking || !button.wasReleasedThisFrame) return;
        tracking = false;
        if (OverUI(position)) return;
        var hit = HitTest(view.ScreenPointToRay(position));
        if (hit == null) return;
        Select(hit);
        Node.TriggerEvent(new BuildingRequestEventArgs(hit.anchor.Id));
    }

    protected void Select(Site site)
    {
        if (selected != null) selected.selection.SetActive(false);
        selected = site;
        if (site != null) site.selection.SetActive(true);
    }

    protected Site HitTest(Ray ray)
    {
        Site hit = null;
        float nearest = float.PositiveInfinity;
        foreach (var site in Sites)
        {
            float width = site.anchor.Type == PlaceHolderType.Core ? 30f : 20f;
            var pad = new Bounds(site.anchor.transform.position, new Vector3(width, .15f, width));
            if (pad.IntersectRay(ray, out float distance) && distance < nearest)
            {
                hit = site;
                nearest = distance;
            }
            if (site.renderers == null) continue;
            foreach (var part in site.renderers)
            {
                if (!part || !part.enabled || !part.gameObject.activeInHierarchy ||
                    !part.bounds.IntersectRay(ray, out distance) || distance >= nearest) continue;
                nearest = distance;
                hit = site;
            }
        }
        return hit;
    }
}
