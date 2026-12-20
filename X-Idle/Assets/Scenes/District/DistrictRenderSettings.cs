using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// ReplaceScene loads the next district additively. Restore the original map
// settings only once the last district has finished unloading.
internal static class DistrictRenderSettings
{
    private static int activeDistricts;
    private static UniversalRenderPipelineAsset pipeline;
    private static float previousDistance;
    private static int previousFrameRate;

    internal static void Acquire()
    {
        if (activeDistricts++ != 0) return;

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

    internal static void Release()
    {
        if (activeDistricts == 0 || --activeDistricts != 0) return;

        if (Application.isMobilePlatform) Application.targetFrameRate = previousFrameRate;
        if (pipeline) pipeline.shadowDistance = previousDistance;
        pipeline = null;
    }
}
