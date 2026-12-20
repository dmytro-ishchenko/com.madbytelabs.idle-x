using UnityEngine;
using UnityEngine.InputSystem;

// Density comparison for the standalone review. The camera and site state stay independent.
[DisallowMultipleComponent]
public sealed class CityCoreCrossingReview : MonoBehaviour
{
    public GameObject[] originalDetails;
    public GameObject newDetails;
    public MeshRenderer[] shadeSurfaces;
    public Material originalShade;
    public Material crossingShade;
    public bool reduced = true;

    public void ShowCrossing(bool value)
    {
        reduced = value;
        foreach (var item in originalDetails) item.SetActive(!value);
        newDetails.SetActive(value);
        foreach (var surface in shadeSurfaces)
            surface.sharedMaterial = value ? crossingShade : originalShade;
    }

    void Update()
    {
        if (Keyboard.current?.dKey.wasPressedThisFrame == true)
            ShowCrossing(!reduced);
    }
}
