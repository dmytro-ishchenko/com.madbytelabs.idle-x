#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MadByteLabs.After.Trailer
{
    // Use the existing friend test assembly. No extra package or runtime bootstrap hook.
    [InitializeOnLoad]
    internal static class TrailerCapture
    {
        internal const int Fps = 30;
        internal static bool Minute => SessionState.GetString(Key + "mode", "") == "minute";
        internal static bool Sync => Minute || SessionState.GetString(Key + "mode", "") == "sync";
        internal static bool Uhd => Sync || SessionState.GetString(Key + "mode", "") == "uhd";
        internal static int Width => Uhd ? 2160 : 1080;
        internal static int Height => Uhd ? 3840 : 1920;
        const string Key = "After.Trailer.";
        const string Menu = "AFTER/Trailer Capture/";
        const string Mobile = "Assets/Settings/Mobile_RPAsset.asset";
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        static readonly Type GameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        static readonly string Root = Path.GetFullPath("Logs/Trailer");
        static string Output => SessionState.GetString(Key + "run", "");
        static bool Running => Output.Length != 0;
        static RenderPipelineAsset previous, active;
        static float delta;
        static bool background;

        static TrailerCapture()
        {
            EditorApplication.playModeStateChanged += Mode;
        }

        [MenuItem(Menu + "Validate Sources")]
        static void Validate()
        {
            var enabled = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            foreach (var path in new[] {"UI", "Map", "District/CityCore", "District/Ironworks"})
                if (!enabled.Contains("Assets/Scenes/" + path + ".unity"))
                    throw new InvalidOperationException("Unavailable production scene: " + path);
            if (!AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(Mobile) || GameView == null)
                throw new InvalidOperationException("Requires Mobile URP and Game View");
            Debug.Log($"Trailer sources present. Editor Game View only, {Width}x{Height} @{Fps}.");
        }

        [MenuItem(Menu + "Record Gameplay Bank")]
        static void Record() => Begin("record");

        [MenuItem(Menu + "Record GP 30 UHD")]
        static void RecordUhd() => Begin("uhd");

        [MenuItem(Menu + "Record Mechanical Dawn UHD")]
        static void RecordSync() => Begin("sync");

        [MenuItem(Menu + "Record Rebuilding Tomorrow UHD")]
        static void RecordMinute() => Begin("minute");

        [MenuItem(Menu + "Preview First Build")]
        static void Preview() => Begin("preview");

        [MenuItem(Menu + "Test Route")]
        static void Test() => Begin("test");

        [MenuItem(Menu + "Stop and Restore")]
        internal static void Stop()
        {
            if (!Running) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
            else Restore();
        }

        static void Begin(string action)
        {
            if (Running || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var output = Path.Combine(Root, DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff"));
            Directory.CreateDirectory(output);
            SessionState.SetString(Key + "run", output);
            SessionState.SetString(Key + "mode", action);
            try
            {
                Validate();
                var scene = SceneManager.GetActiveScene();
                if (SceneManager.sceneCount != 1 || scene.isDirty || string.IsNullOrEmpty(scene.path) ||
                    EditorSceneManager.playModeStartScene)
                    throw new InvalidOperationException("Start from one clean saved scene, with no Play Mode override.");
                Log("Begin " + action + " " + Application.unityVersion + " v" + Application.version + " / " + scene.path);
                SessionState.SetString(Key + "scene", scene.path);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var view = EditorWindow.GetWindow(GameView);
                view.Focus();
                var prop = GameView.GetProperty("selectedSizeIndex", All);
                SessionState.SetInt(Key + "index", (int)prop.GetValue(view));
                prop.SetValue(view, SizeIndex());
                view.Repaint();
                EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Log(error.ToString()); Restore(); }
        }

        static object Group()
        {
            var sizes = GameView.Assembly.GetType("UnityEditor.GameViewSizes");
            var instance = sizes.BaseType.GetProperty("instance", All).GetValue(null);
            var groupType = sizes.GetProperty("currentGroupType", All).GetValue(instance);
            return sizes.GetMethod("GetGroup", All).Invoke(instance, new[] {groupType});
        }

        static int SizeIndex()
        {
            var group = Group();
            var type = group.GetType();
            var n = (int)type.GetMethod("GetTotalCount").Invoke(group, null);
            var size = GameView.Assembly.GetType("UnityEditor.GameViewSize");
            var kind = GameView.Assembly.GetType("UnityEditor.GameViewSizeType");
            for (int i = 0; i < n; i++)
            {
                var entry = type.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                if ((int)size.GetProperty("width", All).GetValue(entry) == Width &&
                    (int)size.GetProperty("height", All).GetValue(entry) == Height &&
                    size.GetProperty("sizeType", All).GetValue(entry).ToString() == "FixedResolution") return i;
            }
            var item = Activator.CreateInstance(size, All, null, new object[] {
                Enum.Parse(kind, "FixedResolution"), Width, Height, "AFTER capture (temporary)" }, null);
            type.GetMethod("AddCustomSize").Invoke(group, new[] {item});
            SessionState.SetInt(Key + "temporary", n);
            return n;
        }

        static void Mode(PlayModeStateChange state)
        {
            if (!Running) return;
            if (state == PlayModeStateChange.EnteredEditMode) { Restore(); return; }
            if (state == PlayModeStateChange.ExitingPlayMode && active)
            {
                SceneManager.sceneLoaded -= EnhanceCameras;
                Time.captureDeltaTime = delta;
                Application.runInBackground = background;
                QualitySettings.renderPipeline = previous;
                UnityEngine.Object.DestroyImmediate(active);
                Log("Restored clock, background and pipeline");
            }
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            try
            {
                if (!string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                    throw new InvalidOperationException("Expected the isolated empty scene");
                EditorWindow.GetWindow(GameView).Focus();
                delta = Time.captureDeltaTime;
                background = Application.runInBackground;
                previous = QualitySettings.renderPipeline;
                active = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(Mobile));
                active.hideFlags = HideFlags.HideAndDontSave;
                if (Uhd) ConfigureQuality();
                QualitySettings.renderPipeline = active;
                Application.runInBackground = true;
                Time.captureFramerate = Fps;
                Log("Play Mode: " + GraphicsSettings.currentRenderPipeline.name);
                TrailerTake.Run(Output, SessionState.GetString(Key + "mode", ""));
            }
            catch (Exception error) { Log(error.ToString()); Stop(); }
        }

        // The test assembly has no direct URP dependency. Modify the isolated clone only.
        static void ConfigureQuality()
        {
            using var settings = new SerializedObject(active);
            settings.FindProperty("m_MSAA").intValue = 8;
            settings.FindProperty("m_RenderScale").floatValue = 2;
            settings.FindProperty("m_MainLightShadowmapResolution").intValue = 8192;
            settings.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;
            settings.FindProperty("m_HDRColorBufferPrecision").intValue = 1;
            settings.FindProperty("m_ColorGradingLutSize").intValue = 65;
            settings.FindProperty("m_UseFastSRGBLinearConversion").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            SceneManager.sceneLoaded += EnhanceCameras;
            Log($"UHD {SystemInfo.graphicsDeviceName} / {Width}x{Height} / 2x render scale / MSAA 8x");
        }

        static void EnhanceCameras(Scene scene, LoadSceneMode mode)
        {
            foreach (var camera in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>(true)))
            {
                if (camera.targetTexture) continue;
                camera.allowMSAA = true;
                camera.allowDynamicResolution = false;
                var data = camera.GetComponent("UniversalAdditionalCameraData");
                if (!data) continue;
                var type = data.GetType();
                // URP takes the stack's AA settings from its base camera even when only
                // the gameplay overlay runs the post-processing pass.
                var aa = type.GetProperty("antialiasing");
                var quality = type.GetProperty("antialiasingQuality");
                aa.SetValue(data, Enum.Parse(aa.PropertyType, "SubpixelMorphologicalAntiAliasing"));
                quality.SetValue(data, Enum.Parse(quality.PropertyType, "High"));
                Log($"{scene.name} / {camera.name}: {aa.GetValue(data)} {quality.GetValue(data)}");
            }
        }

        static void Restore()
        {
            try
            {
                var path = SessionState.GetString(Key + "scene", "");
                if (path.Length > 0 && SceneManager.GetActiveScene().path.Length == 0 &&
                    !SceneManager.GetActiveScene().isDirty)
                    EditorSceneManager.OpenScene(path);
                int index = SessionState.GetInt(Key + "index", -1);
                if (index >= 0)
                {
                    var view = EditorWindow.GetWindow(GameView);
                    GameView.GetProperty("selectedSizeIndex", All).SetValue(view, index);
                    int tmp = SessionState.GetInt(Key + "temporary", -1);
                    if (tmp >= 0)
                    {
                        var group = Group();
                        var entry = group.GetType().GetMethod("GetGameViewSize").Invoke(group, new object[] {tmp});
                        if (entry.GetType().GetProperty("baseText", All)?.GetValue(entry) as string == "AFTER capture (temporary)")
                            group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] {tmp});
                    }
                }
                Log("Edit Mode: " + SceneManager.GetActiveScene().path + " / previous size index " + index);
            }
            catch (Exception e) { Log(e.ToString()); }
            finally
            {
                SessionState.EraseInt(Key + "index");
                SessionState.EraseInt(Key + "temporary");
                SessionState.EraseString(Key + "run");
                SessionState.EraseString(Key + "mode");
                SessionState.EraseString(Key + "scene");
            }
        }

        internal static void Log(string line)
        {
            if (Running) File.AppendAllText(Path.Combine(Output, "capture.log"), DateTime.UtcNow.ToString("o") + " " + line + "\n");
        }
    }
}
#endif
