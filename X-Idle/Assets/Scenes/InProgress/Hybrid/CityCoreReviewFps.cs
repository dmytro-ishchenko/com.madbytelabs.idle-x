using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The review scene reads Input System directly, without an EventSystem.
[DefaultExecutionOrder(-500)]
public sealed class CityCoreReviewFps : MonoBehaviour
{
    private static readonly string[] Names = { "Off", "Hard", "Soft", "Start", "Clear", "Built" };
    private readonly Text[] buttons = new Text[Names.Length];
    private Text label;
    private Rect safeArea;
    private int height, frames, target, previousTarget;
    private double started;
    private Light sun;
    private CityCorePortraitPan pan;
    private CityCoreDaylightReview review;
    private CityCoreClearanceReview clearance;
    private UniversalRenderPipelineAsset pipeline;
    private float previousDistance;
    private LightShadows previousShadows;
    private int pressed = -1;
    private Vector2 down;
    private bool captured, touchInput, built, configured;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    private static void Attach(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "CityCore_HybridReview") return;
        var root = new GameObject("Review FPS", typeof(Canvas));
        SceneManager.MoveGameObjectToScene(root, scene);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        root.AddComponent<CityCoreReviewFps>();
    }

    private void Awake()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (root.TryGetComponent<CityCoreDaylightReview>(out var driver)) review = driver;
            if (root.name == "Shared daylight") sun = root.GetComponent<Light>();
        }
        clearance = review.GetComponent<CityCoreClearanceReview>();
        pan = review.GetComponent<CityCorePortraitPan>();
        label = MakeLabel("FPS");
        for (int i = 0; i < buttons.Length; i++) buttons[i] = MakeLabel(Names[i]);
        Layout();
    }

    private Text MakeLabel(string caption)
    {
        var panel = new GameObject(caption, typeof(Image)).GetComponent<Image>();
        panel.transform.SetParent(transform, false);
        panel.raycastTarget = false;
        panel.color = new Color(.025f, .035f, .045f, .90f);
        panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = panel.rectTransform.pivot = Vector2.up;
        var text = new GameObject("Label", typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(panel.transform, false);
        text.raycastTarget = false;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.alignment = TextAnchor.MiddleCenter;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.text = caption;
        return text;
    }

    private void Layout()
    {
        safeArea = Screen.safeArea;
        height = Screen.height;
        float unit = Mathf.Min(safeArea.width, safeArea.height) / 28f;
        void Place(Text text, float x, float y, float width, float h)
        {
            text.fontSize = Mathf.Max(1, Mathf.FloorToInt(unit));
            var rect = (RectTransform)text.transform.parent;
            rect.sizeDelta = new Vector2(width, h) * unit;
            rect.anchoredPosition = new Vector2(safeArea.xMin, safeArea.yMax - height) + new Vector2(x, -y) * unit;
        }
        Place(label, .4f, .3f, 18, 1.7f);
        for (int i = 0; i < buttons.Length; i++)
            Place(buttons[i], .4f + 4.5f * i + (i >= 3 ? .4f : 0), 2.2f, 4.2f, 2.7f);
    }

    private void OnEnable()
    {
        previousTarget = Application.targetFrameRate;
        previousShadows = sun.shadows;
        pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline)
        {
            previousDistance = pipeline.shadowDistance;
            // Include the far plots in the orthographic view.
            pipeline.shadowDistance = Mathf.Max(previousDistance, 300f);
        }
        configured = true;
        SetRefreshRate();
        Highlight();
    }

    private void SetRefreshRate()
    {
        target = Mathf.CeilToInt((float)Screen.currentResolution.refreshRateRatio.value);
        if (target < 1) target = 60;
        Application.targetFrameRate = target;
        ResetSample();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused && configured) SetRefreshRate();
    }

    private void OnDisable()
    {
        if (!configured) return;
        configured = false;
        Release();
        Application.targetFrameRate = previousTarget;
        if (sun) sun.shadows = previousShadows;
        if (pipeline) pipeline.shadowDistance = previousDistance;
    }

    private void ResetSample()
    {
        started = Time.realtimeSinceStartupAsDouble;
        frames = 0;
        label.text = $"-- FPS   -- ms   / {target}";
    }

    private void Highlight()
    {
        built = pan.populatedPreview.activeSelf;
        for (int i = 0; i < buttons.Length; i++)
        {
            bool selected = i == (int)sun.shadows || i == (built ? 5 : clearance.cleared.activeSelf ? 4 : 3);
            buttons[i].transform.parent.GetComponent<Image>().color = selected
                ? new Color(1f, .75f, .32f) : new Color(.025f, .035f, .045f, .90f);
            buttons[i].color = selected ? Color.black : Color.white;
        }
        ResetSample();
    }

    private void Release()
    {
        if (!captured) return;
        if (pan) pan.enabled = true;
        if (review) review.enabled = true;
        captured = false;
        pressed = -1;
    }

    private void HandleControls()
    {
        var finger = Touchscreen.current?.primaryTouch;
        var mouse = Mouse.current;
        if (!captured)
            touchInput = finger != null && (finger.press.isPressed || finger.press.wasReleasedThisFrame);
        var press = touchInput ? finger?.press : mouse?.leftButton;
        if (press == null) { Release(); return; }
        var pos = touchInput ? finger.position.ReadValue() : mouse.position.ReadValue();
        if (!captured && press.wasPressedThisFrame)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(buttons[i].rectTransform, pos)) continue;
                pressed = i;
                down = pos;
                captured = true;
                pan.enabled = review.enabled = false;
                break;
            }
        }
        if (!captured) return;
        if ((pos - down).magnitude > label.fontSize ||
            (touchInput && finger.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled))
            pressed = -1;
        if (press.isPressed) return;
        int index = pressed;
        Release();
        if (index < 0 || !press.wasReleasedThisFrame ||
            !RectTransformUtility.RectangleContainsScreenPoint(buttons[index].rectTransform, pos)) return;
        if (index < 3) sun.shadows = (LightShadows)index;
        else
        {
            pan.populatedPreview.SetActive(index == 5);
            review.Refresh();
            if (index != 5) clearance.SetCleared(index == 4);
        }
        Highlight();
    }

    private void Update()
    {
        if (Screen.safeArea != safeArea || height != Screen.height) Layout();
        HandleControls();
        if (built != pan.populatedPreview.activeSelf)
        {
            clearance.cleared.SetActive(false);
            Highlight();
        }
        frames++;
        double now = Time.realtimeSinceStartupAsDouble;
        double elapsed = now - started;
        if (elapsed < .5) return;
        label.text = $"{frames / elapsed:0} FPS   {elapsed * 1000 / frames:0.0} ms   / {target}";
        started = now;
        frames = 0;
    }
}