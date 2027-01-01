using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using Data.ContentLibrary;
using Data.Enum;
using Data.Model;
using UnityEngine;

namespace UI.Controller
{
    internal static class WorkDisplay
    {
        private static AssetLibrary s_assets;
        internal static readonly Color Gold = new Color32(255, 206, 122, 255);
        internal static readonly Color Cream = new Color32(245, 226, 196, 255);

        internal static string District(ConstructionJob job) => UiNames.District(job.DistrictOwner);

        internal static string TitleWithDistrict(ConstructionJob job) =>
            Loc.Get(K.Construction.JobLocation, Title(job), District(job));

        internal static string Title(ConstructionJob job)
        {
            if (job.Kind == ConstructionJobKind.ClearRubble)
                return Loc.Get(K.Common.Clear);

            if (!s_assets)
                s_assets = Resources.Load<AssetLibrary>("AssetLibrary");
            string name = s_assets.TryGetBuildingTemplate(job.BuildingTemplateId, out var template)
                ? UiNames.Building(template.BuildingContext.BuildingType) : Loc.Get(K.Common.Building);
            return job.Kind == ConstructionJobKind.Upgrade ? Loc.Get(K.Common.BuildingLevel, name, job.TargetLevel) : name;
        }

        internal static long Seconds(ConstructionJob job, long now) => (job.RemainingMs(now) + 999) / 1000;

        internal static string Duration(int seconds) => seconds > 0 ? Clock(seconds) : UiFormat.Unavailable;

        internal static string Clock(long seconds) => UiFormat.Clock(seconds);
    }
}
