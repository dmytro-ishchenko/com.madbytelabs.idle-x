using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Standalone art review. The original CityCorePortraitPan still owns movement, Home and B.
[DisallowMultipleComponent, RequireComponent(typeof(CityCorePortraitPan))]
public sealed class CityCoreSignalReview : MonoBehaviour
{
    public enum Look { Exodus, Colour, Architecture, Highlight }
    [Serializable] public struct Swatch
    {
        public Material source, colour, highlight;
    }
    [Serializable] public sealed class Site
    {
        public Transform model, foundation, fence;
        public GameObject architecture, contour;
        public Vector3 original;
    }

    public Look look;
    public Site[] sites;
    public Swatch[] street, settlement;
    public Transform surroundings, hqSigns;
    public GameObject[] uncleared;
    public GameObject paint, tar;
    public float rise;
    public int Selected { get; private set; } = -1;

    CityCorePortraitPan pan;
    Camera view;
    bool populated;
    Vector2 down;
    bool tracking;
    float initialOffset;

    void Awake()
    {
        pan = GetComponent<CityCorePortraitPan>();
        view = GetComponent<Camera>();
        populated = pan.populatedPreview.activeSelf;
    }

    public void Apply(Look next, bool force = false)
    {
        if (!pan) pan = GetComponent<CityCorePortraitPan>();
        bool wasOriginal = look == Look.Exodus;
        bool noGrade = next == Look.Exodus;
        bool raised = next == Look.Architecture || next == Look.Highlight;
        bool emphasis = next == Look.Highlight;
        if (force || wasOriginal != noGrade)
            Swap(surroundings, street, noGrade, false);

        look = next;
        populated = pan.populatedPreview.activeSelf;
        foreach (var p in uncleared) p.SetActive(!populated);
        paint.SetActive(!populated || !raised);
        tar.SetActive(!populated || !raised);
        for (int i = 0; i < sites.Length; i++)
        {
            var site = sites[i];
            var live = i == 0 || populated;
            site.architecture.SetActive(live && raised);
            site.contour.SetActive(live && emphasis);
            site.foundation.gameObject.SetActive(!raised);
            if (site.fence) site.fence.gameObject.SetActive(!raised);
            var delta = raised ? Vector3.up * rise : Vector3.zero;
            site.model.position = site.original + delta;
            Swap(site.model, settlement, noGrade, emphasis);
            if (i == 0)
            {
                hqSigns.localPosition = delta;
                foreach (Transform child in hqSigns)
                    if (child.name.StartsWith("Gate approach")) child.localPosition = -delta;
            }
        }
        if (Selected != -1) Select(-1);
    }

    static void Swap(Transform root, Swatch[] palette, bool original, bool emphasis)
    {
        var replace = new Dictionary<Material, Material>(palette.Length * 3);
        foreach (var item in palette)
        {
            Material target = original ? item.source : emphasis ? item.highlight : item.colour;
            replace[item.source] = replace[item.colour] = replace[item.highlight] = target;
        }
        var slots = new List<Material>();
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            renderer.GetSharedMaterials(slots);
            bool changed = false;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i] || !replace.TryGetValue(slots[i], out var to) || slots[i] == to) continue;
                slots[i] = to;
                changed = true;
            }
            if (changed) renderer.SetSharedMaterials(slots);
        }
    }

    public void Select(int index)
    {
        if (look != Look.Highlight || index >= sites.Length || (!populated && index > 0)) index = -1;
        if (index == Selected) return;
        var tint = new MaterialPropertyBlock();
        tint.SetFloat("_Selection", .056f);
        tint.SetFloat("_RimStrength", .38f);
        var glow = new MaterialPropertyBlock();
        glow.SetColor("_BaseColor", new Color(1f,.96f,.65f,1f));
        for (int i = 0; i < sites.Length; i++)
        {
            if (i != Selected && i != index) continue;
            foreach (var r in sites[i].model.GetComponentsInChildren<MeshRenderer>(true))
                r.SetPropertyBlock(i == index ? tint : null);
            sites[i].contour.GetComponent<MeshRenderer>().SetPropertyBlock(i == index ? glow : null);
        }
        Selected = index;
    }

    void LateUpdate()
    {
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.digit0Key.wasPressedThisFrame) Apply(Look.Exodus);
            if (k.digit1Key.wasPressedThisFrame) Apply(Look.Colour);
            if (k.digit2Key.wasPressedThisFrame) Apply(Look.Architecture);
            if (k.digit3Key.wasPressedThisFrame) Apply(Look.Highlight);
            if (k.escapeKey.wasPressedThisFrame) Select(-1);
        }
        if (pan.populatedPreview.activeSelf != populated) Apply(look);
        if (look != Look.Highlight) { tracking = false; return; }
        var touch = Touchscreen.current?.primaryTouch;
        var mouse = Mouse.current;
        bool finger = touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame);
        if (!finger && mouse == null) return;
        var pos = finger ? touch.position.ReadValue() : mouse.position.ReadValue();
        var pressed = finger ? touch.press.wasPressedThisFrame : mouse.leftButton.wasPressedThisFrame;
        var released = finger ? touch.press.wasReleasedThisFrame : mouse.leftButton.wasReleasedThisFrame;
        if (pressed) { down = pos; tracking = true; initialOffset = pan.Offset; }
        if (!tracking) return;
        if ((down-pos).magnitude > Mathf.Max(5f,view.pixelHeight*.009f) || Mathf.Abs(initialOffset-pan.Offset) > 1.2f ||
            (finger && touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled))
            tracking = false;
        if (!released || !tracking) return;
        tracking = false;
        var ray = view.ScreenPointToRay(pos);
        float best = float.PositiveInfinity;
        int hit = -1;
        for (int i = 0; i < sites.Length; i++)
        {
            if (!sites[i].model.gameObject.activeInHierarchy) continue;
            var p = sites[i].model.position;
            float size = i == 0 ? 30f : 20f;
            var baseRect = new Bounds(p, new Vector3(size,.15f,size));
            if (baseRect.IntersectRay(ray, out var enter) && enter < best) { hit=i; best=enter; }
            foreach (var r in sites[i].model.GetComponentsInChildren<MeshRenderer>())
                if (r.enabled && r.bounds.IntersectRay(ray,out var t) && t < best) { hit=i; best=t; }
        }
        Select(hit == Selected ? -1 : hit);
    }

    void OnDisable() { tracking = false; }
}
