using System;
using GameEnvironment.Controller;
using UnityEngine;

// Decide who owns a gesture before CityCorePortraitPan reads it.
[DefaultExecutionOrder(-100)]
public sealed class CityCoreDistrict : HybridDistrict
{
    [Serializable]
    public sealed class Site
    {
        public PlaceHolder anchor;
        public GameObject yard;
        public GameObject vacant;
        public GameObject selection;
        public GameObject[] blocked;
        [NonSerialized] public Renderer[] renderers;
        [NonSerialized] private MeshRenderer surface;
        [NonSerialized] private Material[] originalPaving;
        [NonSerialized] private Vector2? slabCenter;
        [NonSerialized] private MaterialPropertyBlock[] originalProperties;

        public void SetPaving(Material paving)
        {
            if (!paving && originalPaving == null) return;
            if (!surface)
                surface = Array.Find(yard.GetComponentsInChildren<MeshRenderer>(true),
                    renderer => renderer.sharedMaterials.Length == 7);
            if (!surface) return;

            if (paving)
            {
                originalPaving ??= surface.sharedMaterials;
                var materials = surface.sharedMaterials;
                materials[5] = materials[6] = paving;
                surface.sharedMaterials = materials;
                AlignPaving(paving);
            }
            else
            {
                surface.sharedMaterials = originalPaving;
                originalPaving = null;
                if (originalProperties != null)
                {
                    for (int i = 0; i < originalProperties.Length; i++)
                        surface.SetPropertyBlock(originalProperties[i], 5 + i);
                    originalProperties = null;
                }
            }
        }

        // The same building can occupy different cells of the district's paving atlas.
        private void AlignPaving(Material paving)
        {
            if (!slabCenter.HasValue)
            {
                var mesh = surface.GetComponent<MeshFilter>().sharedMesh;
                if (!mesh.isReadable) return;
                var uv = mesh.uv;
                var min = Vector2.one;
                var max = Vector2.zero;
                foreach (var index in mesh.GetIndices(5))
                {
                    min = Vector2.Min(min, uv[index]);
                    max = Vector2.Max(max, uv[index]);
                }
                slabCenter = (min + max) * .5f;
            }

            var scale = paving.mainTextureScale;
            // Shift by complete atlas cells to retain the material's authored tile alignment.
            var cell = new Vector2(scale.x / 4f, scale.y / 2f);
            var center = Vector2.Scale(slabCenter.Value, scale) + paving.mainTextureOffset;
            var offset = paving.mainTextureOffset - new Vector2(
                Mathf.Round((center.x - .5f) / cell.x) * cell.x,
                Mathf.Round((center.y - .5f) / cell.y) * cell.y);
            if (offset == paving.mainTextureOffset && originalProperties == null) return;

            // Only the two concrete submeshes use this texture. Keep the trim and markings intact.
            originalProperties ??= new MaterialPropertyBlock[2];
            var properties = new MaterialPropertyBlock();
            for (int i = 0; i < originalProperties.Length; i++)
            {
                int part = 5 + i;
                if (originalProperties[i] == null)
                {
                    originalProperties[i] = new MaterialPropertyBlock();
                    surface.GetPropertyBlock(originalProperties[i], part);
                }
                surface.GetPropertyBlock(properties, part);
                properties.SetVector("_BaseMap_ST", new Vector4(scale.x, scale.y, offset.x, offset.y));
                surface.SetPropertyBlock(properties, part);
            }
        }
    }

    [Serializable]
    public struct BuildingArt
    {
        public GameObject source;
        public GameObject variant;
        public Material paving;
    }

    public BuildingArt[] art;
    public Site[] sites;
    public CityCorePortraitPan pan;

    protected override BuildingArt[] Art => art;
    protected override Site[] Sites => sites;
    protected override Camera PanCamera => pan.GetComponent<Camera>();
    protected override float PanOffset => pan.Offset;
    protected override void SetPan(float offset) => pan.SetPan(offset);
    protected override float ClampPan(float offset) => pan.ClampPan(offset);

    protected override void BlockPan(bool blocked)
    {
        if (pan) pan.InputBlocked = blocked;
    }
}
