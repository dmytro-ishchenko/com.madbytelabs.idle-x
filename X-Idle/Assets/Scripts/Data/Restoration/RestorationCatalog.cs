using System;
using Data.Enum;
using Newtonsoft.Json;
using UnityEngine;

namespace Data.Restoration
{
    [CreateAssetMenu(menuName = "AFTER/Restoration/Catalog")]
    public sealed class RestorationCatalog : ScriptableObject
    {
        public const int CurrentSchema = 1;
        public const string AuthoringPath = "Assets/AssetDataBase/Restoration/RestorationCatalog.asset";

        internal static RestorationCatalog Load()
        {
            var catalog = Resources.Load<RestorationCatalog>("Restoration/RestorationCatalog");
#if UNITY_EDITOR
            if (!catalog)
                catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<RestorationCatalog>(AuthoringPath);
#endif
            return catalog;
        }

        internal RestorationObjective Current(RestorationSave progress)
        {
            if (SchemaVersion != CurrentSchema || ContentVersion < 1 || Objectives == null)
                return null;

            bool Completed(string id) => progress.Completed.Exists(entry => entry.ObjectiveId == id);
            foreach (var item in Objectives)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Id))
                    return null;
                if (progress.CurrentObjectiveId != null && item.Id != progress.CurrentObjectiveId)
                    continue;
                if (Completed(item.Id))
                    continue;
                return string.IsNullOrEmpty(item.PreviousId) || Completed(item.PreviousId) ? item : null;
            }
            return null;
        }

        internal RestorationObjective Complete(RestorationSave progress, RestorationObjective goal, long timeMs)
        {
            var reward = goal.Reward;
            progress.Completed.Add(new RestorationCompletion
            {
                ObjectiveId = goal.Id, RewardId = reward.Id, ContentVersion = ContentVersion,
                CompletedAtUtcMs = timeMs, StoryPending = true,
                Modifiers = reward.Modifiers, Unlocks = reward.Unlocks
            }.Snapshot());
            var next = Array.Find(Objectives, item => item.PreviousId == goal.Id);
            progress.CurrentObjectiveId = next?.Id;
            return next != null && !progress.Completed.Exists(c => c.ObjectiveId == next.Id) ? next : null;
        }

        public int SchemaVersion = CurrentSchema;
        [Min(1)] public int ContentVersion = 1;
        public RestorationObjective[] Objectives = Array.Empty<RestorationObjective>();
    }

    [Serializable]
    public sealed class RestorationObjective
    {
        public string Id;
        [Tooltip("Empty on the first objective. Otherwise use the preceding objective ID.")]
        public string PreviousId;
        public string Title;
        [TextArea] public string Description;
        [Tooltip("Pacing reference only. Never a time gate.")]
        public int TargetSeconds;
        public BuildingCondition[] Buildings = Array.Empty<BuildingCondition>();
        public TerritoryCondition[] Territory = Array.Empty<TerritoryCondition>();
        public ResourceAmount[] Stock = Array.Empty<ResourceAmount>();
        public ResourceAmount[] Produced = Array.Empty<ResourceAmount>();
        [Tooltip("Stock is checked before payment. Site clearance has its own price.")]
        public ResourceAmount[] Delivery = Array.Empty<ResourceAmount>();
        [Tooltip("Leave these amounts in inventory after a contribution.")]
        public ResourceAmount[] ProtectedReserve = Array.Empty<ResourceAmount>();
        public bool AllowPartialDelivery;
        public RestorationReward Reward = new();
    }

    [Serializable]
    public sealed class BuildingCondition
    {
        public BuildingType Building;
        [Min(1)] public int Level = 1;
        [Min(1)] public int Count = 1;
    }

    public enum TerritoryCheck { DistrictAccess = 1, OpenPlot = 2 }

    [Serializable]
    public sealed class TerritoryCondition
    {
        public TerritoryCheck Check;
        public DistrictName District;
        public string PlotId;
    }

    [Serializable]
    public sealed class ResourceAmount
    {
        public GameResourceType Resource;
        [Min(1)] public int Amount;
    }

    [Serializable]
    public sealed class RestorationReward
    {
        public string Id;
        [TextArea] public string Description;
        public RestorationModifier[] Modifiers = Array.Empty<RestorationModifier>();
        public RestorationUnlock[] Unlocks = Array.Empty<RestorationUnlock>();
    }

    public enum ModifierKind
    {
        EnergyProductionPercent = 1,
        StoragePercent = 2,
        RecipeWaterSavingPercent = 3,
        OfflineHoursAdded = 4,
        NewBuildingDiscountPercent = 5,
        AllProductionPercent = 6
    }

    [Serializable, JsonObject(ItemRequired = Required.Always)]
    public sealed class RestorationModifier
    {
        public ModifierKind Kind;
        [Tooltip("Positive magnitude in the units named by Kind.")]
        public int Value;
    }

    public enum UnlockKind { MinimumCrews = 1, MinimumQueueSlots = 2, RestoredHeadquarters = 3, Archive = 4 }

    [Serializable, JsonObject(ItemRequired = Required.Always)]
    public sealed class RestorationUnlock
    {
        public UnlockKind Kind;
        [Tooltip("Absolute minimum for crews and waiting slots. Use 1 for one-time unlocks.")]
        public int Value = 1;
    }
}
