using System;
using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary.Templates;
using Data.Enum;
using Data.Interface;
using GameEnvironment.Controller;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Run after the panorama bake in a disposable batch editor. Never save the open review scene.
public static class IronworksDistrictBuilder
{
    const string District = "Assets/Scenes/District/Ironworks.unity";
    const string Panorama = "Assets/Scenes/District/IronworksBackground.png";
    const string Template = "Assets/AssetDataBase/Resources/Districts/Ironworks.asset";
    const string ShadowMaterialGuid = "0a28ea325ee8dbf46afbe8b979b31347"; // Shared with City Core.
    const int BackgroundLayer = 1; // TransparentFX
    const float BackgroundDepth = 180f;

    public static void Build()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run this builder in batch mode.");
        var guid = AssetDatabase.AssetPathToGUID(District);
        if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("Existing Ironworks scene required.");
        var scene = EditorSceneManager.OpenScene(IronworksBackgroundBaker.Source);
        var main = Camera.main;
        var pan = main.GetComponent<IronworksPan>();
        var plots = GameObject.Find("Sites").transform;
        var template = AssetDatabase.LoadAssetAtPath<SceneTemplate>(Template);
        if (!template || template.SceneBuildings.Count != 8 || plots.childCount != 8 ||
            !plots.Cast<Transform>().Select(p => p.name).SequenceEqual(template.SceneBuildings.Select(p => p.Id)))
            throw new InvalidOperationException("Ironworks site IDs or order changed.");

        var district = plots.gameObject.AddComponent<IronworksDistrict>();
        district.pan = pan;
        BuildSites(district, template);
        Object.DestroyImmediate(GameObject.Find("Ironworks \u2022 freight yards"));
        if (scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true))
            .Any(r => r.gameObject.layer == BackgroundLayer))
            throw new InvalidOperationException("TransparentFX is in use by a gameplay renderer.");
        StackCameras(main);
        AddGroundShadows();
        if (!EditorSceneManager.SaveScene(scene, District, true) || AssetDatabase.AssetPathToGUID(District) != guid)
            throw new InvalidOperationException("Failed to update the existing Ironworks scene.");
        Check();
    }

    static void BuildSites(IronworksDistrict district, SceneTemplate template)
    {
        var pan = district.pan;
        var review = pan.GetComponent<CityCoreClearanceReview>();
        var gate = review.blocked.Single();
        var occupied = pan.populatedPreview;
        var entry = pan.blockedPreview;
        var art = new Dictionary<GameObject, GameObject>();
        district.sites = new CityCoreDistrict.Site[template.SceneBuildings.Count];

        for (int i = 0; i < district.sites.Length; i++)
        {
            var plot = district.transform.GetChild(i);
            var data = template.SceneBuildings[i];
            bool locked = data.PlaceHolderType == PlaceHolderType.IronworksDataGate;
            if (locked != (i == 7) || data.PlaceHolderType == PlaceHolderType.Core ||
                data.PlaceHolderStatus != (locked ? PlaceHolderStatus.Blocked : PlaceHolderStatus.Unlocked))
                throw new InvalidOperationException("Unexpected plot rules for " + data.Id);

            // The second review lot predates the numbered studies and has a descriptive name.
            string suffix = i == 1 ? "foundry yard" : data.Id;
            var vacant = entry.transform.Find("Vacant \u2022 " + suffix);
            var yard = occupied.transform.Find("Occupied \u2022 " + suffix);
            var selection = yard.Find("Chosen 02");
            var model = yard.Cast<Transform>().Single(t => t.GetComponent<IBuildingView>() != null);
            if (Vector3.Distance(vacant.position, plot.position + .37f * Vector3.up) > .001f ||
                Vector3.Distance(yard.position, vacant.position) > .001f ||
                Vector3.Distance(model.position, yard.position) > .001f ||
                Quaternion.Angle(model.rotation, Quaternion.identity) > .01f ||
                !yard.Find("Settlement 02") || !selection || !vacant.Find("Corners 02") ||
                (locked && (review.cleared != vacant.gameObject || gate.name != "IronworksDataGate")))
                throw new InvalidOperationException("Invalid approved plot " + data.Id);

            // Reuse the actual reviewed variants, including their material and visibility overrides.
            // Workshop appears twice in the preview, but has only one runtime mapping.
            var variant = PrefabUtility.GetCorrespondingObjectFromSource(model.gameObject);
            var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(model.gameObject);
            if (!variant || !source || variant == source || source.GetComponent<IBuildingView>() == null ||
                (art.TryGetValue(source, out var prior) && prior != variant))
                throw new InvalidOperationException("Invalid building variant " + model.name);
            art[source] = variant;

            var anchor = new GameObject("Mount").AddComponent<PlaceHolder>();
            anchor.transform.SetParent(plot, false);
            anchor.transform.position = model.position;
            anchor.SetId(data.Id);
            anchor.SetContentId(data.BuildingTemplateId);
            anchor.SetType(data.PlaceHolderType);
            anchor.SetStatus(data.PlaceHolderStatus);
            Object.DestroyImmediate(model.gameObject);
            district.sites[i] = new CityCoreDistrict.Site
            {
                anchor = anchor,
                selection = Attach(selection, plot),
                yard = Attach(yard, plot),
                vacant = Attach(vacant, plot),
                blocked = locked ? new[] { Attach(gate.transform, plot) } : Array.Empty<GameObject>()
            };
        }

        if (art.Count != 7 || entry.transform.childCount != 0 || occupied.transform.childCount != 0)
            throw new InvalidOperationException("Unexpected preview contents.");
        // Ironworks reuses Settlement 02 on every plot.
        var paving = AssetDatabase.LoadAssetAtPath<Material>(CityCoreDistrictBuilder.EnergyFarmConcrete);
        var baked = new Dictionary<GameObject, GameObject>
        {
            [AssetDatabase.LoadAssetAtPath<BuildingTemplate>(GreenhouseShadowBaker.Template).View] =
                AssetDatabase.LoadAssetAtPath<GameObject>(GreenhouseShadowBaker.Variant),
            [AssetDatabase.LoadAssetAtPath<BuildingTemplate>(WorkshopShadowBaker.Template).View] =
                AssetDatabase.LoadAssetAtPath<GameObject>(WorkshopShadowBaker.Variant),
            [AssetDatabase.LoadAssetAtPath<BuildingTemplate>(RadioTowerShadowBaker.Template).View] =
                AssetDatabase.LoadAssetAtPath<GameObject>(RadioTowerShadowBaker.Variant),
            [AssetDatabase.LoadAssetAtPath<BuildingTemplate>(ScrapYardShadowBaker.Template).View] =
                AssetDatabase.LoadAssetAtPath<GameObject>(ScrapYardShadowBaker.Variant),
            [AssetDatabase.LoadAssetAtPath<BuildingTemplate>(WaterExtractorShadowBaker.Template).View] =
                AssetDatabase.LoadAssetAtPath<GameObject>(WaterExtractorShadowBaker.Variant)
        };
        district.art = art.Select(pair => baked.TryGetValue(pair.Key, out var variant)
            ? new CityCoreDistrict.BuildingArt { source = pair.Key, variant = variant, paving = paving }
            : new CityCoreDistrict.BuildingArt { source = pair.Key, variant = pair.Value }).ToArray();
        pan.populatedPreview = pan.blockedPreview = null;
        Object.DestroyImmediate(review);
        Object.DestroyImmediate(entry);
        Object.DestroyImmediate(occupied);
    }

    // Selection must also work on vacant lots, independently of the occupied yard.
    static GameObject Attach(Transform item, Transform plot)
    {
        item.gameObject.SetActive(false);
        item.SetParent(plot, true);
        return item.gameObject;
    }

    static void StackCameras(Camera main)
    {
        var background = new GameObject("Ironworks panorama").AddComponent<SpriteRenderer>();
        background.gameObject.layer = BackgroundLayer;
        background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Panorama);
        background.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        background.shadowCastingMode = ShadowCastingMode.Off;
        background.receiveShadows = false;
        var t = main.transform;
        background.transform.SetPositionAndRotation(t.position + t.forward * BackgroundDepth, t.rotation);
        if (!background.sprite || !background.sharedMaterial || !main.orthographic ||
            Mathf.Abs(background.sprite.bounds.extents.y - main.orthographicSize) > .001f ||
            background.sprite.bounds.extents.x < 71.25885f ||
            (RenderSettings.fog && RenderSettings.fogStartDistance <= BackgroundDepth))
            throw new InvalidOperationException("The Ironworks panorama does not match the approved view.");

        var overlay = new GameObject("Gameplay Camera").AddComponent<Camera>();
        overlay.CopyFrom(main);
        overlay.transform.SetParent(t, false);
        overlay.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        overlay.cullingMask = ~(1 << BackgroundLayer);
        var top = overlay.GetUniversalAdditionalCameraData();
        top.renderType = CameraRenderType.Overlay;
        top.renderShadows = true;
        top.renderPostProcessing = true;
        if (!top.clearDepth) throw new InvalidOperationException("Overlay must clear depth.");
        main.name = "Background Camera";
        main.cullingMask = 1 << BackgroundLayer;
        var bottom = main.GetUniversalAdditionalCameraData();
        bottom.renderType = CameraRenderType.Base;
        bottom.renderShadows = false;
        bottom.renderPostProcessing = false;
        bottom.cameraStack.Add(overlay);
    }

    static void AddGroundShadows()
    {
        var path = AssetDatabase.GUIDToAssetPath(ShadowMaterialGuid);
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material || !material.shader || ShaderUtil.ShaderHasError(material.shader))
            throw new InvalidOperationException("Cannot use the shared ground shadow receiver.");
        var receiver = GameObject.CreatePrimitive(PrimitiveType.Quad);
        receiver.name = "Ground shadows";
        Object.DestroyImmediate(receiver.GetComponent<Collider>());
        receiver.transform.rotation = Quaternion.Euler(90, 0, 0);
        // Include the afternoon shadows cast beyond the outermost plots.
        receiver.transform.localScale = new Vector3(208, 136, 1);
        var renderer = receiver.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.sharedMaterial = material;
    }

    public static void Check()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run in batch mode.");
        var scene = EditorSceneManager.OpenScene(District);
        var roots = scene.GetRootGameObjects();
        var district = roots.Select(g => g.GetComponent<IronworksDistrict>()).Single(c => c);
        var main = Camera.main;
        var bottom = main.GetUniversalAdditionalCameraData();
        var overlay = bottom.cameraStack.Single();
        var top = overlay.GetUniversalAdditionalCameraData();
        var sun = roots.Select(g => g.GetComponent<Light>()).Single(l => l);
        var volume = sun.GetComponent<Volume>();
        var sprite = GameObject.Find("Ironworks panorama").GetComponent<SpriteRenderer>().sprite;
        if (!sun.enabled || sun.shadows == LightShadows.None || roots.Length != 5 ||
            !volume || !volume.isGlobal || !volume.sharedProfile ||
            bottom.renderPostProcessing || !top.renderPostProcessing ||
            (top.volumeLayerMask.value & (1 << volume.gameObject.layer)) == 0 ||
            !district.pan || district.pan.gameObject != main.gameObject ||
            overlay.transform.parent != main.transform || overlay.transform.localPosition != Vector3.zero ||
            overlay.transform.localRotation != Quaternion.identity || overlay.orthographicSize != main.orthographicSize ||
            overlay.farClipPlane != main.farClipPlane || !top.renderShadows ||
            !sprite || sprite.texture.width != IronworksBackgroundBaker.Width ||
            sprite.texture.height != IronworksBackgroundBaker.Height ||
            !GameObject.Find("Ground shadows").GetComponent<MeshRenderer>().sharedMaterial ||
            district.sites.Length != 8 || district.art.Length != 7 ||
            district.art.Any(a => !a.source || !a.variant) ||
            district.sites.Any(s => !s.anchor || !s.vacant || !s.yard || !s.selection) ||
            district.sites.SelectMany(s => s.blocked).Single().name != "IronworksDataGate" ||
            district.GetComponentsInChildren<MeshRenderer>(true).Any(r =>
                !r.GetComponent<MeshFilter>().sharedMesh || r.sharedMaterials.Any(m => !m)))
            throw new InvalidOperationException("Incomplete Ironworks scene.");
        Debug.Log($"Ironworks ready, {district.sites.Length} plots, {district.art.Length} variants, " +
                  $"camera far {main.farClipPlane}, light {sun.intensity}, shadows {sun.shadows}.");
    }
}
