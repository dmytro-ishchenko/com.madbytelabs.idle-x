using UnityEngine;
using UnityEngine.InputSystem;

// Local study only. CityCorePortraitPan owns all camera movement and the B shortcut.
[DisallowMultipleComponent, RequireComponent(typeof(CityCorePortraitPan))]
public sealed class CityCoreDaylightReview : MonoBehaviour
{
    public Camera earlier;
    public Transform[] models;
    public GameObject[] startOnly;
    public GameObject[] occupied;
    public GameObject[] selection;
    public int Selected { get; private set; } = -1;
    CityCorePortraitPan pan;
    Camera view;
    Vector2 down;
    bool populated, tracking;
    float initialOffset;

    void Awake()
    {
        view = GetComponent<Camera>();
        Refresh();
    }

    public void Refresh()
    {
        if (!pan) pan = GetComponent<CityCorePortraitPan>();
        populated = pan.populatedPreview.activeSelf;
        tracking = false;
        Select(-1);
        foreach (var item in startOnly) item.SetActive(!populated);
        foreach (var item in occupied) item.SetActive(populated);
    }

    public void Select(int index)
    {
        if (index >= models.Length || index < 0 || (index > 0 && !populated)) index = -1;
        if (index == Selected) return;
        if (Selected >= 0) selection[Selected].SetActive(false);
        Selected = index;
        if (index >= 0) selection[Selected].SetActive(true);
    }

    // Compare both views at the same scroll position without changing the district state.
    void SwitchView(bool previous)
    {
        var main = GetComponent<Camera>();
        var next = previous ? earlier : main;
        if (!next || next == view) return;
        float offset = pan.Offset;
        tracking = false;
        main.enabled = !previous;
        GetComponent<CityCorePortraitPan>().enabled = !previous;
        earlier.enabled = previous;
        earlier.gameObject.SetActive(previous);
        view = next;
        pan = view.GetComponent<CityCorePortraitPan>();
        pan.SetPan(offset);
    }

    void LateUpdate()
    {
        var keyboard = Keyboard.current;
        if (keyboard?.digit1Key.wasPressedThisFrame == true) SwitchView(true);
        if (keyboard?.digit2Key.wasPressedThisFrame == true) SwitchView(false);
        if (pan.populatedPreview.activeSelf != populated) Refresh();
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Select(-1);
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
        for (int i = 0; i < models.Length; i++)
        {
            if (!models[i].gameObject.activeInHierarchy) continue;
            var p = models[i].position;
            float size = i == 0 ? 30f : 20f;
            var baseRect = new Bounds(p, new Vector3(size,.15f,size));
            if (baseRect.IntersectRay(ray, out var enter) && enter < best) { hit=i; best=enter; }
            foreach (var r in models[i].GetComponentsInChildren<MeshRenderer>())
                if (r.enabled && r.bounds.IntersectRay(ray,out var t) && t < best) { hit=i; best=t; }
        }
        Select(hit == Selected ? -1 : hit);
    }

    void OnDisable() { tracking = false; }
}
