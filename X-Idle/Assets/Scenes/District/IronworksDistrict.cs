using UnityEngine;

using Site = CityCoreDistrict.Site;
using BuildingArt = CityCoreDistrict.BuildingArt;

// Resolve HUD gestures before IronworksPan processes the same touch.
[DefaultExecutionOrder(-100)]
public sealed class IronworksDistrict : HybridDistrict
{
    public BuildingArt[] art;
    public Site[] sites;
    public IronworksPan pan;

    protected override BuildingArt[] Art => art;
    protected override Site[] Sites => sites;
    protected override Camera PanCamera => pan.GetComponent<Camera>();
    protected override float PanOffset => pan.Offset;

    protected override void BlockPan(bool blocked)
    {
        if (pan) pan.InputBlocked = blocked;
    }
}
