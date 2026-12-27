using System;
using System.Linq;
using Data.ContentLibrary.Templates;
using Data.Interface;
using GameEnvironment.Controller;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class CityCoreDistrictBuilder
{
    const string Folder = "Assets/Scenes/District/CityCoreArt";
    const string District = "Assets/Scenes/District/CityCore.unity";

    // Rebuild from the reviewed hybrid composition in a disposable batch editor.
    public static void Build()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run this builder in batch mode.");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/InProgress/CityCore/Hybrid/CityCore_HybridReview.unity");
        var template = AssetDatabase.LoadAssetAtPath<SceneTemplate>("Assets/AssetDataBase/Resources/Districts/CityCore.asset");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Scenes/District", "CityCoreArt");
        var energyFarm = AssetDatabase.LoadAssetAtPath<BuildingTemplate>(EnergyFarmShadowBaker.Template);
        var warehouse = AssetDatabase.LoadAssetAtPath<BuildingTemplate>(WarehouseShadowBaker.Template);
        var greenhouse = AssetDatabase.LoadAssetAtPath<BuildingTemplate>(GreenhouseShadowBaker.Template);
        var workshop = AssetDatabase.LoadAssetAtPath<BuildingTemplate>(WorkshopShadowBaker.Template);
        var radioTower = AssetDatabase.LoadAssetAtPath<BuildingTemplate>(RadioTowerShadowBaker.Template);
        var waterExtractor = AssetDatabase.LoadAssetAtPath<BuildingTemplate>(WaterExtractorShadowBaker.Template);
        var scrapYard = AssetDatabase.LoadAssetAtPath<BuildingTemplate>(ScrapYardShadowBaker.Template);
        var review = Camera.main.GetComponent<CityCoreDaylightReview>();
        var clearance = Camera.main.GetComponent<CityCoreClearanceReview>();
        var plots = GameObject.Find("Plot anchors — exact footprints").transform;
        var district = plots.gameObject.AddComponent<CityCoreDistrict>();
        district.pan = Camera.main.GetComponent<CityCorePortraitPan>();
        district.sites = new CityCoreDistrict.Site[plots.childCount];
        district.art = new CityCoreDistrict.BuildingArt[review.models.Length];
        var survey = review.startOnly.Single(g => g.name == "Survey paint");
        var tar = review.startOnly.Single(g => g.name == "Old tar edging");
        var blocked = clearance.blocked.Append(tar).ToArray();
        var foundations = review.selection.Select(s => s.transform.parent.gameObject).ToArray();
        var occupied = district.pan.populatedPreview;
        if (plots.childCount != 8 || template.SceneBuildings.Count != 8) throw new Exception("Invalid plot count.");

        for (int i = 0; i < plots.childCount; i++)
        {
            var plot = plots.GetChild(i);
            var data = template.SceneBuildings.Single(p => p.Id == plot.name);
            var model = review.models[i];
            var source = PrefabUtility.GetCorrespondingObjectFromSource(model.gameObject);
            if (!source || source.GetComponent<IBuildingView>() == null ||
                Vector3.Distance(model.position, foundations[i].transform.position) > .001f ||
                Quaternion.Angle(model.rotation, Quaternion.identity) > .01f)
                throw new Exception("Invalid building or foundation: " + model.name);
            bool headquarters = data.PlaceHolderType == Data.Enum.PlaceHolderType.Core;
            GameObject variant;
            Material paving = null;
            if (headquarters)
                variant = AssetDatabase.LoadAssetAtPath<GameObject>(HeadquartersShadowBaker.Variant);
            else if (source == energyFarm.View)
            {
                variant = AssetDatabase.LoadAssetAtPath<GameObject>(EnergyFarmShadowBaker.Variant);
                paving = AssetDatabase.LoadAssetAtPath<Material>(EnergyFarmConcrete);
            }
            else if (source == warehouse.View)
            {
                variant = AssetDatabase.LoadAssetAtPath<GameObject>(WarehouseShadowBaker.Variant);
                paving = AssetDatabase.LoadAssetAtPath<Material>(WarehouseConcrete);
            }
            else if (source == greenhouse.View)
            {
                variant = AssetDatabase.LoadAssetAtPath<GameObject>(GreenhouseShadowBaker.Variant);
                paving = AssetDatabase.LoadAssetAtPath<Material>(GreenhouseConcrete);
            }
            else if (source == workshop.View)
            {
                variant = AssetDatabase.LoadAssetAtPath<GameObject>(WorkshopShadowBaker.Variant);
                paving = AssetDatabase.LoadAssetAtPath<Material>(WorkshopConcrete);
            }
            else if (source == radioTower.View)
            {
                variant = AssetDatabase.LoadAssetAtPath<GameObject>(RadioTowerShadowBaker.Variant);
                paving = AssetDatabase.LoadAssetAtPath<Material>(RadioTowerConcrete);
            }
            else if (source == waterExtractor.View)
            {
                variant = AssetDatabase.LoadAssetAtPath<GameObject>(WaterExtractorShadowBaker.Variant);
                paving = AssetDatabase.LoadAssetAtPath<Material>(WaterExtractorConcrete);
            }
            else if (source == scrapYard.View)
                variant = AssetDatabase.LoadAssetAtPath<GameObject>(ScrapYardShadowBaker.Variant);
            else
                variant = PrefabUtility.SaveAsPrefabAsset(model.gameObject, $"{Folder}/{source.name}.prefab");
            if (!variant) throw new Exception("Could not save " + source.name);
            district.art[i] = new CityCoreDistrict.BuildingArt { source = source, variant = variant, paving = paving };

            var anchor = new GameObject("Mount").AddComponent<PlaceHolder>();
            anchor.transform.SetParent(plot, false);
            anchor.transform.position = model.position;
            anchor.SetId(data.Id);
            anchor.SetContentId(data.BuildingTemplateId);
            anchor.SetType(data.PlaceHolderType);
            anchor.SetStatus(data.PlaceHolderStatus);
            Object.DestroyImmediate(plot.Find("Exact footprint").gameObject);

            GameObject vacant = null;
            if (i == 7)
            {
                vacant = clearance.cleared;
                vacant.transform.SetParent(plot, true);
            }
            else if (i > 0)
            {
                vacant = review.startOnly.Single(g => g.name.StartsWith($"Vacant {i+1:00} "));
                AddCorners(survey.GetComponent<MeshFilter>(), vacant.transform, plot.position, i+1);
            }
            var site = new CityCoreDistrict.Site
            {
                anchor = anchor, selection = review.selection[i], yard = foundations[i],
                vacant = vacant, blocked = i == 7 ? blocked : Array.Empty<GameObject>()
            };
            if (headquarters)
            {
                plot.Find("HQ signal colours").gameObject.SetActive(false);
                SetHeadquartersPaving(site.yard);
            }
            if (source == energyFarm.View)
                SetPaving(site.yard, "Settlement 02", paving, paving);
            if (source == warehouse.View)
                SetPaving(site.yard, WarehouseShadowBaker.Settlement, paving, paving);
            if (source == greenhouse.View)
                SetPaving(site.yard, GreenhouseShadowBaker.Settlement, paving, paving);
            if (source == workshop.View)
                SetPaving(site.yard, WorkshopShadowBaker.Settlement, paving, paving);
            if (source == radioTower.View)
                SetPaving(site.yard, RadioTowerShadowBaker.Settlement, paving, paving);
            if (source == waterExtractor.View)
                SetPaving(site.yard, WaterExtractorShadowBaker.Settlement, paving, paving);
            if (source == scrapYard.View)
                SetScrapYardPaving(site.yard);
            district.sites[i] = site;
            site.yard.SetActive(false);
            site.selection.SetActive(false);
            if (vacant) vacant.SetActive(false);
        }
        foreach (var item in blocked) item.SetActive(false);
        district.pan.populatedPreview = null;
        Object.DestroyImmediate(review.models[0].gameObject);
        Object.DestroyImmediate(occupied);
        Object.DestroyImmediate(survey);
        Object.DestroyImmediate(clearance);
        Object.DestroyImmediate(review);
        if (!EditorSceneManager.SaveScene(scene, District, true)) throw new Exception("District save failed.");
        var saved = EditorSceneManager.OpenScene(District);
        var city = saved.GetRootGameObjects().Select(g => g.GetComponent<CityCoreDistrict>()).Single(c => c);
        if (city.sites.Any(s => !s.anchor || !s.yard || !s.selection) ||
            city.art.Any(a => !a.variant || !a.source) || city.art.Select(a => a.source).Distinct().Count() != 8)
            throw new Exception("Incomplete City Core scene.");
        Debug.Log("City Core ready: 8 sites and 8 variants.");
    }

    // Replace the old footprints on the concrete submeshes while retaining the plot markings.
    public static void SetHeadquartersPaving(GameObject yard)
    {
        var concrete = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/HQ concrete.mat");
        var replacement = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/HQ replacement slab.mat");
        SetPaving(yard, "Settlement 01", concrete, replacement);
    }

    public const string EnergyFarmConcrete = Folder + "/Energy-Farm/Energy Farm concrete.mat";
    public const string WarehouseConcrete = Folder + "/Warehouse/Warehouse concrete.mat";
    public const string GreenhouseConcrete = Folder + "/Greenhouse/Greenhouse concrete.mat";
    public const string WorkshopConcrete = Folder + "/Workshop/Workshop concrete.mat";
    public const string RadioTowerConcrete = Folder + "/RadioTower/Radio Tower concrete.mat";
    public const string WaterExtractorConcrete = Folder + "/WaterExtractor/Water Extractor concrete.mat";
    const string ScrapYardConcrete = Folder + "/Scrap-Yard/Scrap Yard concrete.mat";

    public static void CreateEnergyFarmPaving() => CreatePaving(EnergyFarmConcrete, -1.5f);
    public static void CreateScrapYardPaving() => CreatePaving(ScrapYardConcrete, -2.75f);
    public static void CreateWarehousePaving() => CreatePaving(WarehouseConcrete, -3.75f);

    public static void CreateGreenhousePaving() => CreatePaving(GreenhouseConcrete, -.25f, -1.5f);
    public static void CreateWorkshopPaving() => CreatePaving(WorkshopConcrete, -1.5f, -1.5f);
    public static void CreateRadioTowerPaving() => CreatePaving(RadioTowerConcrete, -3.75f, -1.5f);
    public static void CreateWaterExtractorPaving() => CreatePaving(WaterExtractorConcrete, -2.75f, -1.5f);

    // Settlement 05 starts the upper atlas row.
    static void CreatePaving(string path, float offsetX, float offsetY = -.25f)
    {
        var slab = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/HQ concrete.mat");
        var concrete = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!concrete)
        {
            concrete = new Material(slab);
            AssetDatabase.CreateAsset(concrete, path);
        }
        concrete.mainTextureScale = new Vector2(5f, 2.5f);
        concrete.mainTextureOffset = new Vector2(offsetX, offsetY);
        concrete.color = new Color32(220, 209, 193, 255);
        EditorUtility.SetDirty(concrete);
        AssetDatabase.SaveAssetIfDirty(concrete);
    }

    public static void SetScrapYardPaving(GameObject yard)
    {
        var concrete = AssetDatabase.LoadAssetAtPath<Material>(ScrapYardConcrete);
        SetPaving(yard, "Settlement 03", concrete, concrete);
    }

    static void SetPaving(GameObject yard, string settlement, Material concrete, Material replacement)
    {
        var surface = yard.transform.Find(settlement).GetComponent<MeshRenderer>();
        var materials = surface.sharedMaterials;
        if (!concrete || !replacement || materials.Length != 7)
            throw new Exception("Invalid paving or layout for " + settlement);

        materials[5] = concrete;
        materials[6] = replacement;
        surface.sharedMaterials = materials;
    }

    // The review uses one combined mesh. Each vacant lot must hide independently.
    static void AddCorners(MeshFilter survey, Transform parent, Vector3 center, int number)
    {
        var mesh = survey.sharedMesh;
        var points = mesh.vertices.Select(p => survey.transform.TransformPoint(p)).ToArray();
        var indices = Enumerable.Range(0, points.Length).Where(i =>
            Mathf.Abs(points[i].x-center.x) < 10 && Mathf.Abs(points[i].z-center.z) < 10).ToList();
        var uv = mesh.uv;
        var part = new Mesh
        {
            name = $"Corners {number:00}",
            vertices = indices.Select(i => parent.InverseTransformPoint(points[i])).ToArray(),
            uv = indices.Select(i => uv[i]).ToArray(),
            triangles = mesh.triangles.Where(indices.Contains).Select(i => indices.IndexOf(i)).ToArray()
        };
        if (part.vertexCount == 0) throw new Exception("Missing survey marks on " + parent.name);
        part.RecalculateNormals();
        part.RecalculateTangents();
        string path = $"{Folder}/{part.name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing)
        {
            EditorUtility.CopySerialized(part, existing);
            Object.DestroyImmediate(part);
            part = existing;
        }
        else AssetDatabase.CreateAsset(part, path);
        var go = new GameObject(part.name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = part;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = survey.GetComponent<MeshRenderer>().sharedMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }
}
