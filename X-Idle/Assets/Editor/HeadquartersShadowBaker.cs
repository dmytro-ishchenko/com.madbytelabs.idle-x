using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using GameEnvironment.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class HeadquartersShadowBaker
{
    public const string Variant = "Assets/Scenes/District/CityCoreArt/HQ Relay.prefab";

    [MenuItem("AFTER/City Core/Bake headquarters shadows")]
    public static void Bake()
    {
        var baker = new CityCoreBuildingShadowBaker(
            "Assets/Scenes/InProgress/HQ-Relay/HQ Relay 30x30.prefab", Variant, "HQ", .8f, 52f, 32f,
            new Vector3(.96f, .76f, .96f), false);
        baker.Bake(site => site.anchor.Type == Data.Enum.PlaceHolderType.Core);
    }
}

public static class ScrapYardShadowBaker
{
    public const string Variant = "Assets/Scenes/District/CityCoreArt/Scrap-Yard/Scrap Yard.prefab";
    public const string Template = "Assets/AssetDataBase/Buildings/ScrapYard.asset";

    [MenuItem("AFTER/City Core/Bake Scrap Yard shadows")]
    public static void Bake()
    {
        var template = AssetDatabase.LoadAssetAtPath<Data.ContentLibrary.Templates.BuildingTemplate>(Template);
        var baker = new CityCoreBuildingShadowBaker(
            "Assets/Scenes/InProgress/Scrap-Yard/Scrap Yard 20x20.prefab", Variant, "Scrap Yard", 1f, 40f, 16f,
            new Vector3(1.03f, .87f, 1f), true);
        baker.Bake(site => site.anchor.ContentId == template.Id);
        CityCoreDistrictBuilder.CreateScrapYardPaving();
    }
}

public static class EnergyFarmShadowBaker
{
    public const string Variant = "Assets/Scenes/District/CityCoreArt/Energy-Farm/Energy Farm.prefab";
    public const string Template = "Assets/AssetDataBase/Buildings/EnergyFarm.asset";

    [MenuItem("AFTER/City Core/Bake Energy Farm shadows")]
    public static void Bake()
    {
        var template = AssetDatabase.LoadAssetAtPath<Data.ContentLibrary.Templates.BuildingTemplate>(Template);
        var baker = new CityCoreBuildingShadowBaker(
            "Assets/Scenes/InProgress/Energy-Farm/Energy Farm 20x20.prefab", Variant, "Energy Farm", 1f, 40f, 16f,
            new Vector3(1.03f, .87f, 1f), true);
        baker.Bake(site => site.anchor.ContentId == template.Id);
        CityCoreDistrictBuilder.CreateEnergyFarmPaving();
    }
}

public static class WarehouseShadowBaker
{
    public const string Variant = "Assets/Scenes/District/CityCoreArt/Warehouse/Warehouse.prefab";
    public const string Template = "Assets/AssetDataBase/Buildings/Warehouse.asset";
    public const string Settlement = "Settlement 04";

    [MenuItem("AFTER/City Core/Bake Warehouse shadows")]
    public static void Bake()
    {
        var baker = new CityCoreBuildingShadowBaker(
            "Assets/Scenes/InProgress/Warehouse/Warehouse 20x20.prefab", Variant, "Warehouse", 1f, 40f, 16f,
            new Vector3(1.03f, .87f, 1f), true);
        // The warehouse plot starts vacant, so use its foundation to locate the reference anchor.
        baker.Bake(site => site.yard.transform.Find(Settlement) != null);
        CityCoreDistrictBuilder.CreateWarehousePaving();
    }
}

public static class GreenhouseShadowBaker
{
    public const string Variant = "Assets/Scenes/District/CityCoreArt/Greenhouse/Greenhouse.prefab";
    public const string Template = "Assets/AssetDataBase/Buildings/Greenhouse.asset";
    public const string Settlement = "Settlement 05";

    [MenuItem("AFTER/City Core/Bake Greenhouse shadows")]
    public static void Bake()
    {
        var baker = new CityCoreBuildingShadowBaker(
            "Assets/Scenes/InProgress/Greenhouse/Greenhouse 20x20.prefab", Variant, "Greenhouse", 1f, 40f, 16f,
            new Vector3(1.03f, .87f, 1f), true);
        // The greenhouse plot starts vacant.
        baker.Bake(site => site.yard.transform.Find(Settlement) != null);
        CityCoreDistrictBuilder.CreateGreenhousePaving();
    }
}

public static class WaterExtractorShadowBaker
{
    public const string Variant = "Assets/Scenes/District/CityCoreArt/WaterExtractor/Water Extractor.prefab";
    public const string Template = "Assets/AssetDataBase/Buildings/WaterExtractor.asset";
    public const string Settlement = "Settlement 07";

    [MenuItem("AFTER/City Core/Bake Water Extractor shadows")]
    public static void Bake()
    {
        var baker = new CityCoreBuildingShadowBaker(
            "Assets/Scenes/InProgress/WaterExtractor/Water Extractor 20x20.prefab", Variant, "Water Extractor", 1f, 40f, 16f,
            new Vector3(1.03f, .87f, 1f), true);
        baker.Bake(site => site.yard.transform.Find(Settlement) != null);
        CityCoreDistrictBuilder.CreateWaterExtractorPaving();
    }
}

public static class WorkshopShadowBaker
{
    public const string Variant = "Assets/Scenes/District/CityCoreArt/Workshop/Workshop.prefab";
    public const string Template = "Assets/AssetDataBase/Buildings/Workshop.asset";
    public const string Settlement = "Settlement 06";

    [MenuItem("AFTER/City Core/Bake Workshop shadows")]
    public static void Bake()
    {
        var baker = new CityCoreBuildingShadowBaker(
            "Assets/Scenes/InProgress/Workshop/Workshop 20x20.prefab", Variant, "Workshop", 1f, 40f, 16f,
            new Vector3(1.03f, .87f, 1f), true);
        baker.Bake(site => site.yard.transform.Find(Settlement) != null);
        CityCoreDistrictBuilder.CreateWorkshopPaving();
    }
}

public static class RadioTowerShadowBaker
{
    public const string Variant = "Assets/Scenes/District/CityCoreArt/RadioTower/Radio Tower.prefab";
    public const string Template = "Assets/AssetDataBase/Buildings/RadioTower.asset";
    public const string Settlement = "Settlement 08";

    [MenuItem("AFTER/City Core/Bake Radio Tower shadows")]
    public static void Bake()
    {
        var baker = new CityCoreBuildingShadowBaker(
            "Assets/Scenes/InProgress/RadioTower/Radio Tower 20x20.prefab", Variant, "Radio Tower", 1f, 40f, 16f,
            new Vector3(1.03f, .87f, 1f), true);
        baker.Bake(site => site.yard.transform.Find(Settlement) != null);
        CityCoreDistrictBuilder.CreateRadioTowerPaving();
    }
}

// Red and green encode the highest occluder along each sun ray. Alpha is the filtered ground shadow.
internal sealed class CityCoreBuildingShadowBaker
{
    const string ScenePath = "Assets/Scenes/District/CityCore.unity";
    const string ShaderPath = "Assets/Scenes/District/CityCoreArt/HQ Baked Shadows.shader";
    const int Size = 1024;

    readonly string source, variant, folder, mapPath, name;
    readonly float buildingScale, span, height;
    readonly Vector3 atlasGrade;
    readonly bool shadowOnSlab;
    Vector2 center;

    public CityCoreBuildingShadowBaker(string source, string variant, string name, float buildingScale, float span, float height,
        Vector3 atlasGrade, bool shadowOnSlab)
    {
        this.source = source;
        this.variant = variant;
        this.name = name;
        this.buildingScale = buildingScale;
        this.span = span;
        this.height = height;
        this.atlasGrade = atlasGrade;
        this.shadowOnSlab = shadowOnSlab;
        folder = variant.Substring(0, variant.LastIndexOf('/'));
        mapPath = $"{folder}/{name} Shadow.png";
    }

    public void Bake(Func<CityCoreDistrict.Site, bool> selectSite)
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
            var anchor = district.sites.Single(selectSite).anchor.transform;
            center = new Vector2(anchor.position.x, anchor.position.z);
            var sun = roots.Select(o => o.GetComponent<Light>()).Single(l => l && l.type == LightType.Directional);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (!prefab || !shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException($"Missing {name} prefab or invalid shadow shader.");

            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));

            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            instance.transform.localScale = Vector3.one * buildingScale;
            // Moving parts keep their original shadow-casting materials and follow the light in play mode.
            var crane = instance.GetComponent<ScrapYardCrane>();
            var stationary = instance.GetComponentsInChildren<MeshRenderer>()
                .Where(renderer => (!crane || !crane.IsMovingPart(renderer.transform)) &&
                    !renderer.GetComponentInParent<EnergyFarmRotor>()).ToArray();
            var map = BakeMap(stationary, sun);
            Bind(instance, stationary, sun, map, shader);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (!PrefabUtility.SaveAsPrefabAsset(instance, variant))
                throw new InvalidOperationException($"Failed to save {variant}.");
        }
        finally
        {
            if (instance) UnityEngine.Object.DestroyImmediate(instance);
            if (close) EditorSceneManager.CloseScene(scene, true);
            if (previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    void Bind(GameObject building, MeshRenderer[] stationary, Light sun, Texture2D map, Shader shader)
    {
        var ray = sun.transform.forward;
        var materials = new Dictionary<Material, Material>();
        foreach (var renderer in stationary)
        {
            var sources = renderer.sharedMaterials;
            for (int i = 0; i < sources.Length; i++)
            {
                var original = sources[i];
                // Keep the original glazing shader and its alpha blending.
                if (original.renderQueue >= (int)RenderQueue.Transparent) continue;
                if (!materials.TryGetValue(original, out var material))
                {
                    material = GetMaterial(shader, original.name);
                    bool cutout = original.IsKeywordEnabled("_ALPHATEST_ON");
                    material.SetTexture("_BaseMap", original.GetTexture(cutout ? "_Albedo_Map" : "_BaseMap"));
                    material.SetColor("_BaseColor", original.GetColor("_BaseColor"));
                    foreach (var key in new[] { "_Brightness", "_Contrast", "_Saturation", "_Smoothness" })
                        if (original.HasProperty(key)) material.SetFloat(key, original.GetFloat(key));
                    // Keep the district atlas grading local to the baked materials.
                    if (original.name == "Model - PolygonApocalypse_01_A" ||
                        original.name == "Model - PolygonApocalypseWasteland_01_A")
                    {
                        material.SetFloat("_Brightness", atlasGrade.x);
                        material.SetFloat("_Saturation", atlasGrade.y);
                        material.SetFloat("_Contrast", atlasGrade.z);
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
                    material.SetVector("_Projection", new Vector4(ray.x / -ray.y, ray.z / -ray.y, center.x, center.y));
                    material.SetVector("_Scale", new Vector4(1 / span, height, sun.shadowStrength, .065f));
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
        var shadow = new GameObject(name + " ground shadow").AddComponent<SpriteRenderer>();
        shadow.transform.SetParent(building.transform, false);
        // The shadow map spans a fixed area in world units, independent of the model scale.
        shadow.transform.localScale = Vector3.one / buildingScale;
        shadow.transform.position = new Vector3(center.x, (shadowOnSlab ? building.transform.position.y : 0f) + .01f, center.y);
        shadow.transform.rotation = Quaternion.Euler(90, 0, 0);
        shadow.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(mapPath);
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

    Material GetMaterial(Shader shader, string name)
    {
        string path = $"{folder}/Baked {name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    Texture2D BakeMap(MeshRenderer[] stationary, Light sun)
    {
        Vector3 ray = sun.transform.forward;
        if (ray.y >= 0) throw new InvalidOperationException("Expected daylight from above.");
        var slope = new Vector2(ray.x, ray.z) / -ray.y;
        var heights = new float[Size * Size];
        var contacts = new float[heights.Length];
        foreach (var renderer in stationary)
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
                xy = (xy - center) * (Size / span) + Vector2.one * (Size / 2f);
                if (xy.x < 0 || xy.y < 0 || xy.x >= Size || xy.y >= Size || p.y > height)
                    throw new InvalidOperationException(name + " exceeds the shadow map bounds: " + renderer.name);
                vertices[i] = new Vector3(xy.x, xy.y, p.y);
            }

            // A wire fence uses a cutout sheet for the mesh and solid geometry for its frame.
            // Only the frame should occlude the sun across the full area of its triangles.
            var materials = renderer.sharedMaterials;
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                var material = materials[part];
                if (material.renderQueue >= (int)RenderQueue.Transparent || material.IsKeywordEnabled("_ALPHATEST_ON"))
                    continue;
                var indices = mesh.GetIndices(part);
                for (int i = 0; i < indices.Length; i += 3)
                    Rasterize(vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]], heights, contacts);
            }
        }

        var cast = heights.Select(h => h > 0 ? 1f : 0f).ToArray();
        var soft = CityCoreBackgroundBaker.Blur(CityCoreBackgroundBaker.Blur(cast, 2, Size), 1, Size);
        var contact = CityCoreBackgroundBaker.Blur(CityCoreBackgroundBaker.Blur(contacts, 7, Size), 4, Size);
        var pixels = new Color32[heights.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            int depth = Mathf.RoundToInt(Mathf.Clamp01(heights[i] / height) * 255 * 255);
            float alpha = .72f * sun.shadowStrength * soft[i] + .21f * contact[i];
            pixels[i] = new Color32((byte)(depth / 255), (byte)(depth % 255), 0, (byte)Mathf.RoundToInt(alpha * 255));
        }
        if (!pixels.Any(p => p.a > 0)) throw new InvalidOperationException("Empty shadow for " + name);
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
        try
        {
            texture.SetPixels32(pixels);
            File.WriteAllBytes(mapPath, texture.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
        AssetDatabase.ImportAsset(mapPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(mapPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = Size / span;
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
        var android = importer.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.maxTextureSize = Size;
        android.format = TextureImporterFormat.ASTC_4x4;
        importer.SetPlatformTextureSettings(android);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(mapPath);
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
