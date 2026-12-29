using System;
using System.Collections.Generic;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using Data.Events;
using Data.Model;
using Data.Interface;
using GameEnvironment.Controller;
using GameEnvironment.Factory;
using GameEnvironment.View;
using UnityEngine;
using UnityEngine.EventSystems;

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
    private Sprite plotPaint;
    private bool ready, uiGesture;
    private readonly PointerTap tap = new();
    private float initialOffset;
    private Site selected;

    protected void OnEnable()
    {
        view = PanCamera;
        var effects = Resources.Load<BuildingEffects>(nameof(BuildingEffects));
        plotPaint = effects ? effects.PlotPaint : null;
        BlockPan(true);
        DistrictRenderSettings.Acquire();
    }

    protected void OnDisable()
    {
        DistrictRenderSettings.Release();
        CancelGesture();
        BlockPan(true);
    }

    private void CancelGesture()
    {
        tap.Cancel();
        uiGesture = false;
    }

    protected void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            CancelGesture();
        }
    }

    private Site Find(string id) => Array.Find(Sites, s => s.anchor.Id == id);
    public Transform GetPlaceholderTransform(string id) => Find(id)?.anchor.transform;

    public void ShowPlot(PlaceholderModel plot)
    {
        var site = Find(plot.Id);
        if (site == null) return;
        bool occupied = plot.Status == PlaceHolderStatus.Occupied;
        site.yard.SetActive(occupied);
        if (site.vacant)
        {
            bool available = plot.Status == PlaceHolderStatus.Unlocked;
            site.vacant.SetActive(available);
            if (available && plotPaint && !site.anchor.PlotPaint)
            {
                var paint = new GameObject("PlotPaint").AddComponent<SpriteRenderer>();
                site.anchor.PlotPaint = paint;
                paint.sprite = plotPaint;
                paint.transform.SetParent(site.vacant.transform, false);
                paint.transform.localPosition = Vector3.up * .04f;
                // Align the paint with the district camera so it reads as a plus, not a diagonal cross.
                paint.transform.rotation = Quaternion.Euler(90, PanCamera.transform.eulerAngles.y, 0);
                paint.transform.localScale = Vector3.one * (6.6f / paint.sprite.bounds.size.x);
            }
        }
        site.anchor.ShowObstacles(plot, site.blocked);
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
        if (model.Template.BuildingContext.BuildingType == BuildingType.DestroyedBuilding)
        {
            site.SetPaving(null);
            return;
        }
        // Reuse the district variants, including their material and visibility overrides.
        var artEntry = Array.Find(Art, item => item.source == model.Template.View);
        site.SetPaving(artEntry.paving);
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
        AlignBakedShadow(site);
    }

    private static readonly int ShadowMap = Shader.PropertyToID("_ShadowMap");
    private static readonly int Projection = Shader.PropertyToID("_Projection");

    private static void AlignBakedShadow(Site site)
    {
        if (site.renderers.Length == 0) return;
        var material = site.renderers[0].sharedMaterial;
        if (!material || !material.HasProperty(ShadowMap) || !material.HasProperty(Projection)) return;

        // Additional copies share the same baked texture, but each projects from its own plot.
        var projection = material.GetVector(Projection);
        var position = site.anchor.transform.position;
        if (projection.z == position.x && projection.w == position.z) return;
        projection.z = position.x;
        projection.w = position.z;
        var properties = new MaterialPropertyBlock();
        foreach (var renderer in site.renderers)
        {
            renderer.GetPropertyBlock(properties);
            properties.SetVector(Projection, projection);
            renderer.SetPropertyBlock(properties);
        }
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
            CancelGesture();
            return;
        }
        if (selected != null) Select(null);
        if (!DistrictPointer.TryRead(out var button, out var position))
        {
            CancelGesture();
            return;
        }

        int pointerId = button.device.deviceId;
        if (button.wasPressedThisFrame)
        {
            uiGesture = OverUI(position);
            initialOffset = PanOffset;
            if (uiGesture)
            {
                tap.Cancel();
            }
            else
            {
                tap.Begin(pointerId, position, Mathf.Max(5, view.pixelHeight * .009f));
            }
        }
        BlockPan(uiGesture && button.isPressed);
        if (!tap.Tracking) return;
        if (Mathf.Abs(initialOffset - PanOffset) > 1.2f)
        {
            tap.Cancel();
            return;
        }

        if (!tap.Sample(pointerId, position, button.wasReleasedThisFrame)) return;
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
            if (site.anchor.PlotBounds.IntersectRay(ray, out float distance) && distance < nearest)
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
