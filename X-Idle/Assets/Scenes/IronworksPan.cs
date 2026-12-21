using UnityEngine;
using UnityEngine.InputSystem;

// Standalone review camera. The scene is saved at the crossing with the examples hidden.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class IronworksPan : MonoBehaviour
{
    // Visible district edges measured along camera.right from the crossing, in Unity units.
    private const float LeftEdge = -71.25885f;
    private const float RightEdge = 71.25885f;
    private const float KeyboardSpeed = 43f;

    // Map.unity / MapScrollRect, converted from canvas coordinates to camera space.
    private const float DecelerationRate = 0.025f;
    private const float Elasticity = 0.16f;
    private const float ReferenceHeight = 1920f;
    private const float SpringTravel = 48f;

    public GameObject populatedPreview, blockedPreview;
    public bool InputBlocked { get; set; }
    public float Offset { get; private set; }

    private Camera _camera;
    private Vector3? _center;
    private InputControl<Vector2> _drag;
    private float _previousX;
    private float _halfWidth;
    private float _min, _max, _spring;
    private float _velocity, _stillTime;
    private bool _moving;

    private void Awake()
    {
        _center = transform.position;
        SetPan(0f);
    }

    public static float PanDelta(float deltaPixels, float orthographicSize, int pixelHeight)
        => pixelHeight > 0 ? -2f * orthographicSize * deltaPixels / pixelHeight : 0f;

    // Explicit previews and Home should always land immediately, without residual inertia.
    public void SetPan(float offset)
    {
        StopMotion();
        if (!_camera) _camera = GetComponent<Camera>();
        _halfWidth = _camera.orthographicSize * _camera.aspect;
        _min = Mathf.Min(0f, LeftEdge + _halfWidth);
        _max = Mathf.Max(0f, RightEdge - _halfWidth);
        _spring = Mathf.Min(2f * _camera.orthographicSize * SpringTravel / ReferenceHeight,
            .5f * Mathf.Min(-_min, _max));
        MoveTo(offset);
    }

    private void MoveTo(float offset)
    {
        _center ??= transform.position - transform.right * Offset;
        float clamped = Mathf.Clamp(offset, _min, _max);
        if (clamped != offset) _velocity = 0f;
        if (clamped == Offset) return;

        Offset = clamped;
        transform.position = _center.Value + transform.right * Offset;
    }

    public float ClampPan(float offset) => Rest(offset);

    private float Rest(float offset) => Mathf.Clamp(offset, _min + _spring, _max - _spring);

    private void StopMotion()
    {
        _drag = null;
        _moving = false;
        _velocity = _stillTime = 0f;
    }

    private void OnDisable() => StopMotion();
    private void OnApplicationFocus(bool focused)
    {
        if (!focused) StopMotion();
    }

    private void Update() => UpdatePan(Time.unscaledDeltaTime);

    private void UpdatePan(float dt)
    {
        if (!_camera || _halfWidth != _camera.orthographicSize * _camera.aspect)
            SetPan(Offset);

        if (InputBlocked)
        {
            StopMotion();
            MoveTo(Rest(Offset));
            return;
        }

        var keyboard = populatedPreview ? Keyboard.current : null;
        if (keyboard != null)
        {
            if (keyboard.bKey.wasPressedThisFrame && populatedPreview != null)
                {
                    populatedPreview.SetActive(!populatedPreview.activeSelf);
                    blockedPreview.SetActive(!populatedPreview.activeSelf);
                }
            if (keyboard.homeKey.wasPressedThisFrame)
            {
                SetPan(0f);
                return;
            }
        }

        if (_halfWidth <= 0f) return;
        var pointer = DragPosition(out bool cancel);
        if (cancel || (_drag != null && !_drag.device.added))
        {
            StopMotion();
            return;
        }

        if (pointer != null)
        {
            float x = pointer.ReadValue().x;
            if (pointer != _drag)
            {
                StopMotion();
                _drag = pointer;
                _moving = Rest(Offset) != Offset;
            }
            else
            {
                DragBy(PanDelta(x - _previousX, _camera.orthographicSize, _camera.pixelHeight), dt);
            }
            _previousX = x;
            return;
        }

        _drag = null;
        int direction = (keyboard?.rightArrowKey.isPressed == true ? 1 : 0)
                      - (keyboard?.leftArrowKey.isPressed == true ? 1 : 0);
        if (direction != 0)
            DragBy(direction * KeyboardSpeed * dt, dt);
        else if (_moving && dt > 0f)
            Glide(dt);
    }

    private void DragBy(float delta, float dt)
    {
        // Undo the previous edge resistance before applying this frame's finger travel.
        // This also lets a drag reverse immediately at the hard limit.
        float previous = Offset;
        if (delta != 0f)
        {
            float rest = Rest(Offset);
            float stretch = Offset - rest;
            float width = 2f * _halfWidth;
            float raw = rest + stretch / (.55f * (1f - Mathf.Abs(stretch) / width)) + delta;
            float target = Rest(raw);
            float extra = raw - target;
            MoveTo(target + extra * .55f / (1f + Mathf.Abs(extra) * .55f / width));
        }

        if (dt <= 0f) return;
        float travel = Offset - previous;
        _stillTime = travel == 0f ? _stillTime + dt : 0f;
        if (_velocity * travel < 0f) _velocity = 0f;
        _velocity = Mathf.Lerp(_velocity, travel / dt, dt * 10f);
        if (_stillTime >= .1f || Offset <= _min || Offset >= _max) _velocity = 0f;
        _moving = _velocity != 0f || Rest(Offset) != Offset;
    }

    private void Glide(float dt)
    {
        float rest = Rest(Offset);
        if (rest != Offset)
        {
            float next = Mathf.SmoothDamp(Offset, rest, ref _velocity, Elasticity, Mathf.Infinity, dt);
            if (Mathf.Abs(next - rest) < .001f)
            {
                next = rest;
                _velocity = 0f;
            }
            MoveTo(next);
        }
        else
        {
            _velocity *= Mathf.Pow(DecelerationRate, dt);
            if (Mathf.Abs(_velocity) < 2f * _camera.orthographicSize / ReferenceHeight)
                _velocity = 0f;
            MoveTo(Offset + _velocity * dt);
        }
        _moving = _velocity != 0f || Rest(Offset) != Offset;
    }

    private static InputControl<Vector2> DragPosition(out bool cancel)
    {
        cancel = false;
        InputControl<Vector2> finger = null;
        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if ((touch.press.wasReleasedThisFrame && touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled) ||
                    (touch.press.isPressed && finger != null))
                {
                    cancel = true;
                    return null;
                }
                if (touch.press.isPressed) finger = touch.position;
            }
        }
        if (finger != null) return finger;
        var mouse = Mouse.current;
        return mouse != null && mouse.leftButton.isPressed ? mouse.position : null;
    }
}

