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
    }

    [Serializable]
    public struct BuildingArt
    {
        public GameObject source;
        public GameObject variant;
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
