using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// One static shadow map per headquarters. The red and green channels encode the
// highest occluder along each sun ray. Alpha is the filtered shadow on the street.
public static class HeadquartersShadowBaker
{
    const string Folder = "Assets/Scenes/District/CityCoreArt/";
    const string MapPath = Folder + "HQ Shadow.png";
    const float BuildingScale = .8f;
    const int Size = 1024;
    const float Span = 52f;
    const float Height = 32f;
    static readonly Vector2 Center = new Vector2(8, -9);

    const string Source = "Assets/Scenes/InProgress/HQ-Relay/HQ Relay 30x30.prefab";
    const string ScenePath = "Assets/Scenes/District/CityCore.unity";
    public const string Variant = Folder + "HQ Relay.prefab";

    [MenuItem("AFTER/City Core/Bake headquarters shadows")]
    public static void Bake()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Bake in Edit Mode.");
        var previous = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool close = !scene.isLoaded;
        if (close) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        GameObject instance = null;
        try
        {
            var roots = scene.GetRootGameObjects();
            var district = roots.Select(o => o.GetComponent<CityCoreDistrict>()).Single(d => d);
            var anchor = district.sites.Single(s => s.anchor.Type == Data.Enum.PlaceHolderType.Core).anchor.transform;
            var sun = roots.Select(o => o.GetComponent<Light>()).Single(l => l && l.type == LightType.Directional);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "HQ Baked Shadows.shader");
            if (!prefab || !shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Missing HQ prefab or invalid shadow shader.");

            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            instance.transform.localScale = Vector3.one * BuildingScale;
            var map = BakeMap(instance, sun);
            Bind(instance, sun, map, shader);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (!PrefabUtility.SaveAsPrefabAsset(instance, Variant))
                throw new InvalidOperationException("Failed to save HQ Relay.");
        }
        finally
        {
            if (instance) UnityEngine.Object.DestroyImmediate(instance);
            if (close) EditorSceneManager.CloseScene(scene, true);
            if (previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    static void Bind(GameObject building, Light sun, Texture2D map, Shader shader)
    {
        var ray = sun.transform.forward;
        var materials = new Dictionary<Material, Material>();
        foreach (var renderer in building.GetComponentsInChildren<MeshRenderer>())
        {
            var sources = renderer.sharedMaterials;
            for (int i = 0; i < sources.Length; i++)
            {
                var original = sources[i];
                if (!materials.TryGetValue(original, out var material))
                {
                    material = GetMaterial(shader, original.name);
                    bool cutout = original.IsKeywordEnabled("_ALPHATEST_ON");
                    material.SetTexture("_BaseMap", original.GetTexture(cutout ? "_Albedo_Map" : "_BaseMap"));
                    material.SetColor("_BaseColor", original.GetColor("_BaseColor"));
                    foreach (var key in new[] { "_Brightness", "_Contrast", "_Saturation", "_Smoothness" })
                        if (original.HasProperty(key)) material.SetFloat(key, original.GetFloat(key));
                    // Grade only the HQ copies of the shared equipment and entrance atlases.
                    if (original.name == "Model - PolygonApocalypse_01_A" ||
                        original.name == "Model - PolygonApocalypseWasteland_01_A")
                    {
                        material.SetFloat("_Brightness", .96f);
                        material.SetFloat("_Saturation", .76f);
                        material.SetFloat("_Contrast", .96f);
                    }
                    material.SetColor("_EmissionColor", original.IsKeywordEnabled("_EMISSION")
                        ? original.GetColor("_EmissionColor") : Color.clear);
                    if (cutout)
                    {
                        material.EnableKeyword("_ALPHATEST_ON");
                        material.SetFloat("_Cutout", 1);
                        material.SetFloat("_Cull", (float)CullMode.Off);
                    }
                    material.SetTexture("_ShadowMap", map);
                    material.SetVector("_Projection", new Vector4(ray.x / -ray.y, ray.z / -ray.y, Center.x, Center.y));
                    material.SetVector("_Scale", new Vector4(1 / Span, Height, sun.shadowStrength, .065f));
                    EditorUtility.SetDirty(material);
                    AssetDatabase.SaveAssetIfDirty(material);
                    materials.Add(original, material);
                }
                sources[i] = material;
            }
            renderer.sharedMaterials = sources;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // A sprite follows building visibility without extending the district's mesh hit boxes.
        var shadow = new GameObject("HQ ground shadow").AddComponent<SpriteRenderer>();
        shadow.transform.SetParent(building.transform, false);
        // The shadow map spans a fixed area in world units, independent of the model scale.
        shadow.transform.localScale = Vector3.one / BuildingScale;
        shadow.transform.position = new Vector3(Center.x, .01f, Center.y);
        shadow.transform.rotation = Quaternion.Euler(90, 0, 0);
        shadow.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MapPath);
        shadow.shadowCastingMode = ShadowCastingMode.Off;
        shadow.receiveShadows = false;
        var ground = GetMaterial(shader, "Ground");
        ground.SetTexture("_ShadowMap", map);
        ground.EnableKeyword("_GROUND");
        ground.SetFloat("_Ground", 1);
        ground.SetFloat("_Cull", (float)CullMode.Off);
        ground.SetFloat("_ZWrite", 0);
        ground.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        ground.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        ground.renderQueue = (int)RenderQueue.Transparent - 101;
        EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssetIfDirty(ground);
        shadow.sharedMaterial = ground;
    }

    static Material GetMaterial(Shader shader, string name)
    {
        string path = Folder + "Baked " + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Texture2D BakeMap(GameObject building, Light sun)
    {
        Vector3 ray = sun.transform.forward;
        if (ray.y >= 0) throw new InvalidOperationException("Expected daylight from above.");
        var slope = new Vector2(ray.x, ray.z) / -ray.y;
        var heights = new float[Size * Size];
        var contacts = new float[heights.Length];
        foreach (var renderer in building.GetComponentsInChildren<MeshRenderer>())
        {
            if (!renderer.enabled) continue;
            var filter = renderer.GetComponent<MeshFilter>();
            var mesh = filter.sharedMesh;
            var vertices = mesh.vertices;
            var matrix = filter.transform.localToWorldMatrix;
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = matrix.MultiplyPoint3x4(vertices[i]);
                var xy = new Vector2(p.x, p.z) + slope * p.y;
                xy = (xy - Center) * (Size / Span) + Vector2.one * (Size / 2f);
                if (xy.x < 0 || xy.y < 0 || xy.x >= Size || xy.y >= Size || p.y > Height)
                    throw new InvalidOperationException("HQ exceeds the shadow map bounds: " + renderer.name);
                vertices[i] = new Vector3(xy.x, xy.y, p.y);
            }

            var indices = mesh.triangles;
            for (int i = 0; i < indices.Length; i += 3)
                Rasterize(vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]], heights, contacts);
        }

        var cast = heights.Select(h => h > 0 ? 1f : 0f).ToArray();
        var soft = CityCoreBackgroundBaker.Blur(CityCoreBackgroundBaker.Blur(cast, 2, Size), 1, Size);
        var contact = CityCoreBackgroundBaker.Blur(CityCoreBackgroundBaker.Blur(contacts, 7, Size), 4, Size);
        var pixels = new Color32[heights.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            int depth = Mathf.RoundToInt(Mathf.Clamp01(heights[i] / Height) * 255 * 255);
            float alpha = .72f * sun.shadowStrength * soft[i] + .21f * contact[i];
            pixels[i] = new Color32((byte)(depth / 255), (byte)(depth % 255), 0, (byte)Mathf.RoundToInt(alpha * 255));
        }
        if (!pixels.Any(p => p.a > 0)) throw new InvalidOperationException("Empty HQ shadow.");
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
        try
        {
            texture.SetPixels32(pixels);
            File.WriteAllBytes(MapPath, texture.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
        AssetDatabase.ImportAsset(MapPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(MapPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = Size / Span;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = false;
        importer.sRGBTexture = false;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsOutline = false;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath);
    }

    static void Rasterize(Vector3 a, Vector3 b, Vector3 c, float[] heights, float[] contacts)
    {
        var ab = b - a;
        var ac = c - a;
        float area = ab.x * ac.y - ab.y * ac.x;
        if (Mathf.Abs(area) < .00001f) return;
        int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x)));
        int right = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x)));
        int bottom = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y)));
        int top = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y)));
        for (int y = bottom; y <= top; y++)
            for (int x = left; x <= right; x++)
            {
                float dx = x + .5f - a.x;
                float dy = y + .5f - a.y;
                float u = (dx * ac.y - dy * ac.x) / area;
                float v = (dy * ab.x - dx * ab.y) / area;
                if (u < 0 || v < 0 || u + v > 1) continue;
                float height = a.z + u * ab.z + v * ac.z;
                int k = x + y * Size;
                heights[k] = Mathf.Max(heights[k], height);
                if (height < 1.2f) contacts[k] = 1;
            }
    }
}
