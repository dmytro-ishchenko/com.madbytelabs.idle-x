using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Only the Ironworks review scenes need the mobile override. No changes to the shared URP asset.
[InitializeOnLoad]
internal static class IronworksMobilePreview
{
    const string Folder = "Assets/Scenes/InProgress/Ironwork/";
    // The far edge of the ground is 276 m from Entry. Match the City Core district allowance.
    const float ShadowDistance = 300f;

    static int previousQuality, previewQuality;
    static RenderPipelineAsset originalPipeline;
    static UniversalRenderPipelineAsset preview;
    static bool playing;

    static IronworksMobilePreview()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        SceneManager.activeSceneChanged += OnActiveScene;
        AssemblyReloadEvents.beforeAssemblyReload += Restore;
        EditorApplication.quitting += Restore;

        // A script reload during Play Mode does not fire EnteredPlayMode again.
        if (EditorApplication.isPlaying && EditorApplication.isPlayingOrWillChangePlaymode)
        {
            playing = true;
            EditorApplication.delayCall += Refresh;
        }
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        playing = state == PlayModeStateChange.EnteredPlayMode;
        Refresh();
    }

    static void OnActiveScene(Scene previous, Scene current) => Refresh();

    static void Refresh()
    {
        var scene = SceneManager.GetActiveScene();
        if (!playing || !scene.IsValid() || (!scene.path.StartsWith(Folder, StringComparison.Ordinal) &&
            scene.path != "Assets/Scenes/Approved/Ironworks_B17R.unity" &&
            scene.path != IronworksBackgroundBaker.Source))
        {
            Restore();
            return;
        }
        if (preview) return;

        // Standalone can exclude the Mobile quality level in Play Mode. Use the same mobile URP in either case.
        const string mobilePath = "Assets/Settings/Mobile_RPAsset.asset";
        var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(mobilePath);
        if (!mobile)
        {
            Debug.LogError("Ironworks preview requires " + mobilePath);
            return;
        }

        previousQuality = QualitySettings.GetQualityLevel();
        int mobileLevel = Array.IndexOf(QualitySettings.names, "Mobile");
        previewQuality = mobileLevel < 0 ? previousQuality : mobileLevel;
        preview = UnityEngine.Object.Instantiate(mobile);
        preview.name = mobile.name + " (Ironworks preview)";
        preview.hideFlags = HideFlags.HideAndDontSave;
        preview.shadowDistance = Mathf.Max(ShadowDistance, mobile.shadowDistance);
        if (previousQuality != previewQuality) QualitySettings.SetQualityLevel(previewQuality, true);
        originalPipeline = QualitySettings.renderPipeline;
        QualitySettings.renderPipeline = preview;
    }

    static void Restore()
    {
        if (!preview) return;
        int current = QualitySettings.GetQualityLevel();
        if (current != previewQuality) QualitySettings.SetQualityLevel(previewQuality, true);
        if (QualitySettings.renderPipeline == preview) QualitySettings.renderPipeline = originalPipeline;
        int target = current == previewQuality ? previousQuality : current;
        if (target != previewQuality) QualitySettings.SetQualityLevel(target, true);
        UnityEngine.Object.DestroyImmediate(preview);
        preview = null;
        originalPipeline = null;
    }
}

