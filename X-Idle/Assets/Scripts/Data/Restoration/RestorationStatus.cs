using System;
using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary;
using Data.Enum;
using Data.Persistent;

namespace Data.Restoration
{
    // A live, non-authorizing view. Keep the editable catalog and the delivery quote private.
    public sealed class RestorationPreview
    {
        public RestorationStatus Status { get; }
        public string Title { get; }
        public bool AllowPartialDelivery { get; }
        public int Step { get; }
        public int Total { get; }
        public IReadOnlyList<(ModifierKind Kind, int Value)> Modifiers { get; }
        public IReadOnlyList<(UnlockKind Kind, int Value)> Unlocks { get; }

        internal RestorationPreview(RestorationCatalog catalog, RestorationObjective goal, RestorationStatus status)
        {
            Status = status;
            Title = goal.Title;
            AllowPartialDelivery = goal.AllowPartialDelivery;
            Step = Array.IndexOf(catalog.Objectives, goal) + 1;
            Total = catalog.Objectives.Length;
            Modifiers = Array.ConvertAll(goal.Reward.Modifiers, m => (m.Kind, m.Value));
            Unlocks = Array.ConvertAll(goal.Reward.Unlocks, u => (u.Kind, u.Value));
        }
    }

    // A read-only projection of one confirmed city checkpoint. Readiness never authorizes a debit.
    public sealed class RestorationStatus
    {
        public string ObjectiveId { get; }
        public IReadOnlyList<BuildingProgress> Buildings { get; }
        public IReadOnlyList<TerritoryProgress> Territory { get; }
        public IReadOnlyList<ResourceProgress> Stock { get; }
        public IReadOnlyList<ResourceProgress> Produced { get; }
        public IReadOnlyList<DeliveryProgress> Delivery { get; }
        public bool RequirementsMet { get; }
        public bool DeliveryAvailable { get; }
        public bool IsReady => RequirementsMet && DeliveryAvailable;

        internal static RestorationStatus Evaluate(RestorationObjective goal, SaveModel city,
            IAssetLibrary assets, Func<DistrictName, bool> canEnter) => new(goal, city, assets, canEnter);

        private RestorationStatus(RestorationObjective goal, SaveModel city, IAssetLibrary assets,
            Func<DistrictName, bool> canEnter)
        {
            ObjectiveId = goal.Id;
            Buildings = Array.AsReadOnly(Array.ConvertAll(goal.Buildings, rule => new BuildingProgress(rule, city, assets)));
            Territory = Array.AsReadOnly(Array.ConvertAll(goal.Territory, rule => new TerritoryProgress(rule, city, canEnter)));

            double Available(ResourceAmount rule) =>
                city.Resources.Find(r => r.ResourceType == rule.Resource)?.Amount ?? 0;
            Stock = Array.AsReadOnly(Array.ConvertAll(goal.Stock, rule => new ResourceProgress(rule,
                Available(rule), city.Restoration.Paid(goal.Id, rule.Resource))));
            Delivery = Array.AsReadOnly(Array.ConvertAll(goal.Delivery, rule => new DeliveryProgress(rule,
                Available(rule), city.Restoration.Paid(goal.Id, rule.Resource),
                goal.ProtectedReserve?.FirstOrDefault(r => r.Resource == rule.Resource)?.Amount ?? 0)));
            Produced = Array.AsReadOnly(Array.ConvertAll(goal.Produced, rule => new ResourceProgress(rule,
                city.Restoration.Produced.Find(total => total.Resource == rule.Resource)?.Amount ?? 0)));

            RequirementsMet = Buildings.All(b => b.Met) && Territory.All(t => t.Met) &&
                Stock.All(s => s.Met) && Produced.All(p => p.Met);
            DeliveryAvailable = Delivery.All(d => d.Met);
        }
    }

    public readonly struct ResourceProgress
    {
        public GameResourceType Resource { get; }
        public double Current { get; }
        public int Required { get; }
        // Stock already contributed to this same objective must not be required a second time.
        public int Contributed { get; }
        public bool Met => Current + Contributed >= Required;

        internal ResourceProgress(ResourceAmount rule, double current, int contributed = 0)
        {
            Resource = rule.Resource;
            Required = rule.Amount;
            Current = current;
            Contributed = contributed;
        }
    }

    public readonly struct BuildingProgress
    {
        public BuildingType Building { get; }
        public int RequiredLevel { get; }
        public int RequiredCount { get; }
        public int HighestLevel { get; }
        public int QualifyingCount { get; }
        public bool Met => QualifyingCount >= RequiredCount;

        internal BuildingProgress(BuildingCondition rule, SaveModel city, IAssetLibrary assets)
        {
            Building = rule.Building;
            RequiredLevel = rule.Level;
            RequiredCount = rule.Count;
            HighestLevel = QualifyingCount = 0;
            if (!assets.TryGetBuildingTemplateByType(rule.Building, out var template))
                return;

            foreach (var site in city.Buildings)
            {
                // During an upgrade Level still describes the last completed level.
                if (site.BuildingTemplateId != template.Id ||
                    site.Construction is not (ConstructionStatus.None or ConstructionStatus.Upgrading))
                    continue;
                HighestLevel = Math.Max(HighestLevel, site.Level);
                if (site.Level >= rule.Level)
                    QualifyingCount++;
            }
        }
    }

    public readonly struct TerritoryProgress
    {
        public TerritoryCheck Check { get; }
        public DistrictName District { get; }
        public string PlotId { get; }
        public bool Met { get; }

        internal TerritoryProgress(TerritoryCondition rule, SaveModel city, Func<DistrictName, bool> canEnter)
        {
            Check = rule.Check;
            District = rule.District;
            PlotId = rule.PlotId;
            Met = rule.Check switch
            {
                TerritoryCheck.DistrictAccess => canEnter(rule.District),
                TerritoryCheck.OpenPlot => city.PlaceHolders.Exists(p => p.DistrictOwner == rule.District &&
                    p.Id == rule.PlotId && p.PlaceHolderStatus is PlaceHolderStatus.Unlocked or PlaceHolderStatus.Occupied),
                _ => false
            };
        }
    }
}
