using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class CityCoreHybridBuilder
{
    const string Folder = "Assets/Scenes/InProgress/CityCore/Hybrid/";
    const string Output = Folder + "CityCore_HybridReview.unity";
    const int BackgroundLayer = 1; // TransparentFX
    const float Center = 2.305f;

    public static void Build()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run in a separate batch editor.");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Approved/CityCore_IndustrialReview.unity");
        // Keep the approved volume, but remove the review-only shortcut and pipeline override.
        var grading = Object.FindAnyObjectByType<ChurchLaneColorReview>();
        if (!grading || !grading.GetComponent<Volume>().sharedProfile)
            throw new Exception("Missing Industrial Daylight profile.");
        grading.gameObject.name = "City Core • Industrial Daylight";
        Object.DestroyImmediate(grading);
        var main = Camera.main;
        var review = main.GetComponent<CityCoreDaylightReview>();
        var crossing = main.GetComponent<CityCoreCrossingReview>();
        if (!crossing) crossing = Object.FindAnyObjectByType<CityCoreCrossingReview>();
        foreach (var shade in crossing.shadeSurfaces) Object.DestroyImmediate(shade.gameObject);
        Object.DestroyImmediate(crossing);
        Object.DestroyImmediate(review.earlier.gameObject);
        var city = GameObject.Find("City Core  •  Crossroads");
        // Survey, quarantine and tar markings belong to the vacant state.
        foreach (var item in review.startOnly)
            if (item.transform.IsChildOf(city.transform)) item.transform.SetParent(null, true);
        BuildClearance(city, review);
        Object.DestroyImmediate(city);
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "District overview camera") Object.DestroyImmediate(root);
        }
        if (scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true))
            .Any(r => r.gameObject.layer == BackgroundLayer))
            throw new Exception("Background layer is in use.");

        var overlay = new GameObject("Gameplay Camera").AddComponent<Camera>();
        overlay.CopyFrom(main);
        overlay.transform.SetParent(main.transform, false);
        overlay.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        overlay.cullingMask = ~(1 << BackgroundLayer);
        var top = overlay.GetUniversalAdditionalCameraData();
        top.renderType = CameraRenderType.Overlay;
        if (!top.clearDepth) throw new Exception("Overlay must clear depth.");
        top.renderShadows = true;
        // Post-process the completed camera stack exactly once.
        top.renderPostProcessing = true;
        main.name = "Background Camera";
        main.cullingMask = 1 << BackgroundLayer;
        var bottom = main.GetUniversalAdditionalCameraData();
        bottom.renderShadows = false;
        bottom.renderPostProcessing = false;
        bottom.renderType = CameraRenderType.Base;
        bottom.cameraStack.Add(overlay);

        var background = new GameObject("City Core panorama").AddComponent<SpriteRenderer>();
        background.gameObject.layer = BackgroundLayer;
        background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Scenes/District/CityCoreBackground.png");
        background.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        background.shadowCastingMode = ShadowCastingMode.Off;
        background.receiveShadows = false;
        var t = main.transform;
        background.transform.SetPositionAndRotation(t.position + t.forward * 195 + t.right * Center, t.rotation);
        if (!background.sprite || !background.sharedMaterial) throw new Exception("Missing panorama.");

        var receiver = GameObject.CreatePrimitive(PrimitiveType.Quad);
        receiver.name = "Ground shadows";
        Object.DestroyImmediate(receiver.GetComponent<Collider>());
        receiver.transform.rotation = Quaternion.Euler(90, 0, 0);
        receiver.transform.localScale = new Vector3(132, 132, 1);
        var mesh = receiver.GetComponent<MeshRenderer>();
        mesh.shadowCastingMode = ShadowCastingMode.Off;
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "GroundShadows.shader");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Receiver shader failed: " + string.Join(", ", ShaderUtil.GetShaderMessages(shader).Select(m => m.message)));
        const string materialPath = Folder + "GroundShadows.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        mesh.sharedMaterial = material;
        var pan = main.GetComponent<CityCorePortraitPan>();
        if (!pan.populatedPreview.activeSelf || review.models.Any(m => !m.gameObject.activeInHierarchy))
            throw new Exception("Missing building.");
        if (scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Count() != 2)
            throw new Exception("Unexpected cameras.");
        if (!EditorSceneManager.SaveScene(scene, Output, true)) throw new Exception("Save failed.");
        Debug.Log("Hybrid review saved.");
        Check();
    }

    // Keep the original dark parking surface with the ruin. Reuse the same
    // standard vacant slab and survey-mark geometry as lot 03 once cleared.
    static void BuildClearance(GameObject city, CityCoreDaylightReview review)
    {
        var state = review.gameObject.AddComponent<CityCoreClearanceReview>();
        var rubble = review.startOnly.Single(g => g.name.Contains("Clearance preview"));
        state.blocked = new[] { rubble, review.startOnly.Single(g => g.name == "Quarantine paint"),
            review.startOnly.Single(g => g.name.Contains("Condemned entrance")) };
        var ground = city.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "Cleared foundations");
        var plots = GameObject.Find("Plot anchors — exact footprints").transform;
        var site = plots.GetChild(7).position;
        // The approved ground already shows the cleared lot. Retain its original
        // scorched surface as a separate overlay for the locked state.
        var scorched = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "Scorched paving 08.asset");
        if (!scorched) throw new Exception("Missing scorched pavement for lot 08.");
        var scorch = new GameObject(scorched.name);
        scorch.transform.SetParent(rubble.transform, true);
        scorch.transform.position = site + Vector3.up * .001f;
        scorch.AddComponent<MeshFilter>().sharedMesh = scorched;
        var renderer = scorch.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = ground.GetComponent<MeshRenderer>().sharedMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        var survey = review.startOnly.Single(g => g.name == "Survey paint").GetComponent<MeshFilter>();
        var sample = review.startOnly.Single(g => g.name.StartsWith("Vacant 03"));
        var vacant = Object.Instantiate(sample, survey.transform, true);
        vacant.name = "Vacant 08";
        vacant.transform.position += site - plots.GetChild(2).position;
        var paint = ExtractSurface(survey, plots.GetChild(2).position, 10f, "Survey corners 08", vacant.transform);
        paint.transform.position += site - plots.GetChild(2).position;
        // Align the atlas with the half-turn used by the panorama baker.
        var surface = vacant.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "Old surface 03");
        var mesh = Object.Instantiate(surface.sharedMesh);
        mesh.uv = mesh.uv.Select(p => new Vector2(.75f, .25f) - p).ToArray();
        surface.sharedMesh = StoreMesh(mesh, "Cleared asphalt 08");
        surface.name = "Old surface 08";
        state.cleared = vacant;
        vacant.SetActive(false);
    }

    static GameObject ExtractSurface(MeshFilter source, Vector3 center, float radius, string name, Transform parent)
    {
        var mesh = source.sharedMesh;
        var points = mesh.vertices.Select(p => source.transform.TransformPoint(p)).ToArray();
        var indices = Enumerable.Range(0, points.Length).Where(i =>
            Mathf.Abs(points[i].x - center.x) <= radius && Mathf.Abs(points[i].z - center.z) <= radius).ToList();
        var faces = mesh.triangles.Where(indices.Contains).Select(i => indices.IndexOf(i)).ToArray();
        if (faces.Length == 0 || faces.Length % 3 != 0) throw new Exception("Invalid surface " + name);
        var uv = mesh.uv;
        var part = new Mesh { vertices = indices.Select(i => points[i] - center).ToArray(),
            uv = indices.Select(i => uv[i]).ToArray(), triangles = faces };
        part.RecalculateNormals();
        part.RecalculateTangents();
        var go = new GameObject(name);
        go.transform.position = center;
        go.transform.SetParent(parent, true);
        go.AddComponent<MeshFilter>().sharedMesh = StoreMesh(part, name);
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static Mesh StoreMesh(Mesh mesh, string name)
    {
        mesh.name = name;
        string path = Folder + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }

    public static void Check()
    {
        var scene = EditorSceneManager.OpenScene(Output);
        var main = Camera.main;
        var overlay = main.GetUniversalAdditionalCameraData().cameraStack.Single();
        var pan = main.GetComponent<CityCorePortraitPan>();
        var review = main.GetComponent<CityCoreDaylightReview>();
        var sprite = GameObject.Find("City Core panorama").GetComponent<SpriteRenderer>();
        var sun = GameObject.Find("Shared daylight").GetComponent<Light>();
        var folder = Path.GetFullPath("Library/Hybrid");
        Directory.CreateDirectory(folder);
        var renderers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).ToArray();
        Debug.Log($"Hybrid renderers including inactive: {renderers.Length}, sun {sun.shadows}");
        foreach (var size in new[] { (540,1200), (900,1200), (540,960), (500,1200), (1027,1376) })
        {
            var (w,h) = size;
            var target = new RenderTexture(w,h,24);
            var read = new Texture2D(w,h,TextureFormat.RGB24,false);
            var previous = RenderTexture.active;
            try
            {
                main.aspect = overlay.aspect = (float)w/h;
                main.targetTexture = target;
                void Capture(string name)
                {
                    var req = new RenderPipeline.StandardRequest { destination = target };
                    RenderPipeline.SubmitRenderRequest(main,req);
                    RenderPipeline.SubmitRenderRequest(main,req);
                    RenderTexture.active = target;
                    read.ReadPixels(new Rect(0,0,w,h),0,0);
                    File.WriteAllBytes($"{folder}/{w}-{name}.png",read.EncodeToPNG());
                }
                foreach (bool built in new[] { false,true })
                {
                    pan.populatedPreview.SetActive(built);
                    review.Refresh();
                    var clearance = main.GetComponent<CityCoreClearanceReview>();
                    if (!built)
                    {
                        clearance.SetCleared(true);
                        pan.SetPan(100);
                        if (h == 1200 && w != 500) Capture("cleared-1");
                        clearance.SetCleared(false);
                    }
                    foreach (int side in new[] { -1,0,1 })
                    {
                        pan.SetPan(side * 100);
                        var p = main.WorldToViewportPoint(sprite.transform.position);
                        if (Mathf.Abs((p.x - .5f) * 128 * main.aspect + pan.Offset - Center) > .001f ||
                            Mathf.Abs(p.y - .5f) > .0001f || overlay.transform.position != main.transform.position ||
                            Mathf.Abs(pan.Offset + side * 64 * main.aspect - (side < 0 ? -65.77f : side > 0 ? 70.38f : 0)) > .001f)
                            throw new Exception("Camera mismatch");
                        if (h == 1200 && w != 500) Capture($"{(built ? "built" : "start")}-{side}");
                    }
                }
                if (w == 900)
                {
                    pan.SetPan(0);
                    sun.shadows = LightShadows.None;
                    Capture("off");
                    sun.shadows = LightShadows.Hard;
                    Capture("hard");
                    sun.shadows = LightShadows.Soft;
                    GameObject.Find("Ground shadows").GetComponent<Renderer>().enabled = false;
                    Capture("no-receiver");
                    GameObject.Find("Ground shadows").GetComponent<Renderer>().enabled = true;
                }
            }
            finally
            {
                main.targetTexture = null;
                RenderTexture.active = previous;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(read);
            }
        }
        Debug.Log("Hybrid camera checks passed: 30/30.");
    }
}
