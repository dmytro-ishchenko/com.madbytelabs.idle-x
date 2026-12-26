using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Compare the two grades without moving the camera or changing the district.
[DisallowMultipleComponent, RequireComponent(typeof(Volume))]
public sealed class ChurchLaneColorReview : MonoBehaviour
{
    public VolumeProfile sunlit;
    public VolumeProfile soft;
    public UniversalAdditionalCameraData[] cameras;

    // Keep the far plots in the orthographic view within the shadow range.
    private const float ReviewShadowDistance = 300f;
    private RenderPipelineAsset originalPipeline;
    private UniversalRenderPipelineAsset previewPipeline;

    private void OnEnable()
    {
        if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset pipeline ||
            pipeline.shadowDistance >= ReviewShadowDistance) return;

        originalPipeline = QualitySettings.renderPipeline;
        previewPipeline = Instantiate(pipeline);
        previewPipeline.hideFlags = HideFlags.HideAndDontSave;
        previewPipeline.shadowDistance = ReviewShadowDistance;
        QualitySettings.renderPipeline = previewPipeline;
    }

    private void OnDisable()
    {
        if (!previewPipeline) return;

        if (QualitySettings.renderPipeline == previewPipeline)
            QualitySettings.renderPipeline = originalPipeline;

        Destroy(previewPipeline);
        previewPipeline = null;
        originalPipeline = null;
    }

    private void Update()
    {
        if (Keyboard.current?.vKey.wasPressedThisFrame != true) return;

        var volume = GetComponent<Volume>();
        if (!volume.enabled)
        {
            volume.sharedProfile = sunlit;
            volume.enabled = true;
        }
        else if (volume.sharedProfile == sunlit)
        {
            volume.sharedProfile = soft;
        }
        else
        {
            volume.enabled = false;
        }

        foreach (var camera in cameras)
            camera.renderPostProcessing = volume.enabled;
    }
}
