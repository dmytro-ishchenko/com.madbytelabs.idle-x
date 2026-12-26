using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class IronworksBackgroundBaker
{
    internal const string Source = "Assets/Scenes/Approved/Ironworks_B23.unity";
    const string Output = "Assets/Scenes/District/IronworksBackground.png";
    internal const int Width = 4096, Height = 3676;

    // The complete pan, including elastic travel, fits into a single orthographic render.
    // Run in a fresh Editor process with graphics enabled. Never save the filtered scene.
    public static void Bake()
    {
        if (!Application.isBatchMode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
            SystemInfo.maxTextureSize < Width)
            throw new InvalidOperationException("Use a graphics-enabled batch Editor with support for 4K textures.");
        var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        if (!mobile || !mobile.supportsMainLightShadows) throw new InvalidOperationException("Missing Mobile shadows.");
        var previous = QualitySettings.GetQualityLevel();
        var level = Array.IndexOf(QualitySettings.names, "Mobile");
        if (level >= 0) QualitySettings.SetQualityLevel(level, true);
        var oldPipeline = QualitySettings.renderPipeline;
        var profile = Object.Instantiate(mobile);
        profile.hideFlags = HideFlags.HideAndDontSave;
        profile.shadowDistance = Mathf.Max(300f, mobile.shadowDistance);
        profile.renderScale = 1f;
        try
        {
            QualitySettings.renderPipeline = profile;
            var scene = EditorSceneManager.OpenScene(Source);
            var yard = GameObject.Find("Ironworks • freight yards");
            var sun = GameObject.Find("Afternoon");
            var camera = GameObject.Find("Entry").GetComponent<Camera>();
            var pan = camera.GetComponent<IronworksPan>();
            if (!yard || !sun || !sun.GetComponent<Light>() || !pan || !pan.blockedPreview || !pan.populatedPreview ||
                GameObject.Find("Sites").transform.childCount != 8 ||
                !camera.orthographic || camera.orthographicSize != 64f ||
                Quaternion.Angle(camera.transform.rotation, Quaternion.Euler(35,40,0)) > .01f)
                throw new InvalidOperationException("Unexpected Ironworks review hierarchy or framing.");
            // Grade the panorama and live buildings together on the final gameplay camera.
            var cameraData = camera.GetUniversalAdditionalCameraData();
            var volume = sun.GetComponent<Volume>();
            if (!volume || !volume.isGlobal || !volume.sharedProfile || !cameraData.renderPostProcessing)
                throw new InvalidOperationException("Missing Ironworks daylight settings.");
            cameraData.renderPostProcessing = false;
            foreach (var root in scene.GetRootGameObjects())
                if (root != yard && root != sun && root != camera.gameObject) root.SetActive(false);
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            if (!yard.activeInHierarchy || pan.blockedPreview.activeInHierarchy || pan.populatedPreview.activeInHierarchy ||
                renderers.Length == 0 || renderers.Any(r => !r.transform.IsChildOf(yard.transform)))
                throw new InvalidOperationException("Unexpected renderers. All plot states must be excluded.");
            Debug.Log($"Ironworks static renderers {renderers.Length}, mobile scale {profile.renderScale}, shadows {profile.shadowDistance} m");
            pan.SetPan(0);
            File.WriteAllBytes("Library/Ironworks-Control.png", Capture(camera, Width/2, Height/2));
            File.WriteAllBytes(Output, Capture(camera, Width, Height));
            Import();
        }
        finally
        {
            QualitySettings.renderPipeline = oldPipeline;
            if (level >= 0) QualitySettings.SetQualityLevel(previous, true);
            Object.DestroyImmediate(profile);
        }
    }

    static byte[] Capture(Camera camera, int w, int h)
    {
        var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(w, h, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.aspect = (float)w/h;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,w,h),0,0,false);
            return pixels.EncodeToPNG();
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
        }
    }

    static void Import()
    {
        AssetDatabase.ImportAsset(Output, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Output);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = Height/128f;
        importer.maxTextureSize = Width;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.isReadable = false;
        importer.sRGBTexture = true;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsOutline = false;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
        foreach (var platform in new[] { "Android", "iPhone" })
        {
            var mobile = importer.GetPlatformTextureSettings(platform);
            mobile.overridden = true;
            mobile.maxTextureSize = Width;
            mobile.format = TextureImporterFormat.ASTC_4x4;
            importer.SetPlatformTextureSettings(mobile);
        }
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Output);
        if (!sprite || sprite.texture.width != Width || sprite.texture.height != Height ||
            sprite.rect.size != new Vector2(Width,Height) || sprite.vertices.Length != 4 ||
            Mathf.Abs(sprite.bounds.size.y - 128) > .001f || sprite.bounds.size.x < 142.5177f)
            throw new InvalidOperationException("Invalid Ironworks panorama import.");
        Debug.Log($"Ironworks verified {sprite.rect.size}, {sprite.pixelsPerUnit} px/unit, world size {sprite.bounds.size}");
    }
}
