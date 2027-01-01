using System;
using System.Collections.Generic;
using System.Linq;
using Data.Enum;
using Data.Events;
using Data.Model;
using NUnit.Framework;
using static Data.Enum.BuildingType;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed partial class CampaignSessionTests
    {
        // Targets are priorities, not predetermined start times. An occupied plot can have
        // only one order. The loop can still dispatch other work to free crews and slots.
        private sealed class Target
        {
            internal int Stage, Level;
            internal BuildingType Type;
            internal string PlotId;
        }

        private readonly List<Target> m_targets = new();
        private readonly List<ConstructionJob> m_jobs = new();
        private string m_gateId, m_hqId;

        private void Plan(bool guided)
        {
            var plots = m_app.UserPlaceHolderData.Values;
            var free = new Queue<PlaceholderModel>(plots.Where(p => p.Status == PlaceHolderStatus.Unlocked &&
                    p.DistrictOwner is DistrictName.CityCore or DistrictName.Ironworks)
                .OrderBy(p => p.DistrictOwner == DistrictName.CityCore ? 0 : 1)
                .ThenBy(p => p.Id, StringComparer.Ordinal));
            var hq = plots.Single(p => p.PlaceHolderType == PlaceHolderType.Core && p.DistrictOwner == DistrictName.CityCore);
            var gate = plots.Single(p => p.PlaceHolderType == PlaceHolderType.IronworksDataGate);
            m_gateId = gate.Id;
            m_hqId = hq.Id;
            var ring = plots.Single(p => p.PlaceHolderType == PlaceHolderType.InnerRingB &&
                p.DistrictOwner == DistrictName.CityCore);
            var farm = free.Dequeue();
            var yard = free.Dequeue();
            var store = free.Dequeue();
            var pump = free.Dequeue();
            var garden = free.Dequeue();
            var shop = free.Dequeue();
            var tower = free.Dequeue();

            void Need(int stage, PlaceholderModel site, BuildingType type, int level) =>
                m_targets.Add(new Target { Stage = stage, PlotId = site.Id, Type = type, Level = level });

            // Mirror the guided order through HQ2. The separate Play Mode test owns the UI.
            Need(1, farm, EnergyFarm, 1);
            Need(1, yard, ScrapYard, 1);
            if (guided)
            {
                Need(1, store, Warehouse, 1);
                Need(1, yard, ScrapYard, 2);
                Need(1, hq, MainBuilding, 2);
            }
            Need(1, farm, EnergyFarm, 2);
            if (!guided) Need(1, yard, ScrapYard, 2);
            Need(2, store, Warehouse, 2);
            if (!guided) Need(2, hq, MainBuilding, 2);
            Need(3, farm, EnergyFarm, 4);
            Need(3, yard, ScrapYard, 4);
            Need(3, pump, WaterExtractor, 3);
            Need(3, garden, Greenhouse, 3);
            Need(4, hq, MainBuilding, 3);
            if (m_industry?.FarmBeforeWorkshop == true) Need(4, farm, EnergyFarm, 5);
            Need(4, shop, Workshop, 5);
            if (m_industry?.HqFirst == true) Need(5, hq, MainBuilding, 4);
            if (m_industry?.FarmWithHq == true) Need(5, farm, EnergyFarm, 5);
            Need(5, store, Warehouse, 5);
            if (m_industry?.HqFirst != true) Need(5, hq, MainBuilding, 4);
            Need(5, tower, RadioTower, 1);
            Need(5, gate, DestroyedBuilding, 0);
            if (m_variant == Variant.EarlyClear) Need(5, ring, DestroyedBuilding, 0);
            // A prepared city uses a spare site while the gate is still closed.
            bool prepare = m_supply?.PrepareStorage == true;
            var secondStore = prepare ? free.Dequeue() : gate;
            Need(prepare ? 5 : 6, secondStore, Warehouse, 1);
            Need(prepare ? 5 : 6, store, Warehouse, 6);
            Need(6, farm, EnergyFarm, 8);
            if (m_industry?.PreparePump == true) Need(6, pump, WaterExtractor, 4);
            if (m_variant != Variant.EarlyClear) Need(7, ring, DestroyedBuilding, 0);
            Need(8, hq, MainBuilding, 5);
            void Storage()
            {
                Need(8, store, Warehouse, 11);
                Need(8, secondStore, Warehouse, 4);
            }
            if (m_variant != Variant.ProductionFirst) Storage();
            Need(8, shop, Workshop, 10);
            Need(8, pump, WaterExtractor, 8);
            if (m_variant == Variant.ProductionFirst) Storage();
            Need(9, ring, ScrapYard, 1);
            Need(9, farm, EnergyFarm, 14);
            Need(9, pump, WaterExtractor, 10);
            Need(9, garden, Greenhouse, 13);
            Need(9, secondStore, Warehouse, 13);
            bool earlyStore = m_variant is Variant.PrepareWarehouse or Variant.PrepareFinale;
            bool earlyShop = m_variant is Variant.PrepareWorkshop or Variant.PrepareFinale;
            if (earlyStore) Need(9, store, Warehouse, 16);
            if (earlyShop) Need(9, shop, Workshop, 15);
            if (!earlyStore) Need(10, store, Warehouse, 16);
            if (!earlyShop) Need(10, shop, Workshop, 15);
            Need(m_finale?.EarlyTower == true ? 9 : 10, tower, RadioTower, 5);
            Need(10, prepare ? gate : free.Dequeue(), ScrapYard, 1);
        }

        private bool Satisfied(Target target)
        {
            var plot = m_app.UserPlaceHolderData[target.PlotId];
            if (target.Level == 0) return !plot.HasRubble;
            if (plot.Status != PlaceHolderStatus.Occupied) return false;
            var building = m_app.UserBuildingsData.BuildingsMap[plot.Id];
            return !building.IsBusy && building.Template.BuildingContext.BuildingType == target.Type &&
                building.Level >= target.Level;
        }

        private bool Dispatch(int stage, bool guided, out string waiting)
        {
            waiting = "production";
            int crews = m_variant == Variant.Serial ? 1 : m_app.CrewCount;
            int slots = UsesQueue ? m_app.QueueCapacity : 0;
            if (stage == 9 && m_region != null) m_region.LimitOrders(ref crews, ref slots);
            m_rewards?.LimitOrders(stage, ref crews, ref slots);
            if (m_app.ActiveJobs.Count >= crews && m_app.QueuedJobs.Count >= slots)
            {
                waiting = "slots";
                return false;
            }

            bool tutorial = guided && stage == 1 && m_app.UserBuildingsData.BuildingsMap[m_hqId].Level < 2;
            foreach (var target in m_targets)
            {
                // Look ahead without placing orders. A route can defer useful work even
                // when prerequisites for the current objective are still out of reach.
                bool future = target.Stage > stage;
                if (future && tutorial) break;
                if (Satisfied(target)) continue;
                var site = m_app.UserPlaceHolderData[target.PlotId];
                if (!m_app.IsPlotReserved(site.Id) && m_app.CanEnterDistrict(site.DistrictOwner) &&
                    TryOrder(target, submit: !future, out var price))
                {
                    if (future)
                    {
                        waiting = $"deferred {target.Type} {site.Id}";
                        return false;
                    }
                    var job = m_app.ActiveJobs.Concat(m_app.QueuedJobs).Single(j => j.PlotId == site.Id);
                    Assert.That(job.QueuedAtUtcMs, Is.EqualTo(m_app.UtcMilliseconds));
                    m_jobs.Add(job);
                    RecordAction($"{job.Kind} {target.Type} L{job.TargetLevel} {site.Id} {job.State} quote={price}");
                    return true;
                }
                if (!future) waiting = m_app.IsPlotReserved(site.Id) ? "reserved" : "requirements";
                // No buying around a locked tutorial prompt.
                if (tutorial) break;
                // Keep the gate affordable before preparing 06 or 07 on the second crew.
                if (m_supply?.GateFirst == true && stage == 5 && site.Id == m_gateId &&
                    !m_app.IsPlotReserved(site.Id)) break;
                // Reserve enough Scrap to launch HQ4 first. Once it starts the
                // second crew can work through the Warehouse upgrades.
                if (m_industry?.HqFirst == true && stage == 5 && site.Id == m_hqId &&
                    !m_app.IsPlotReserved(site.Id)) break;
            }
            return false;
        }

        private bool TryOrder(Target target, bool submit, out string price)
        {
            var plot = m_app.UserPlaceHolderData[target.PlotId];
            price = "free";
            BuildingProcessEventArgs command = null;
            IList<ResourceContextModel> costs;
            if (target.Level == 0)
            {
                var clearance = m_app.PreviewClearance(plot.Id).Requirements;
                if (clearance?.CanUpgrade != true) return false;
                costs = clearance.Resources;
            }
            else if (plot.Status == PlaceHolderStatus.Unlocked)
            {
                if (!m_assets.TryGetBuildingTemplateByType(target.Type, out var template))
                    throw new InvalidOperationException(target.Type.ToString());
                var build = m_app.GetCreateBuildingContext(template);
                if (!build.HasValidCost || !build.MeetsRequirements) return false;
                costs = build.Resources;
                command = new BuildingProcessEventArgs(plot.Id, template.Id, BuildingActionType.CreateBuildingRequest);
            }
            else
            {
                if (plot.Status != PlaceHolderStatus.Occupied || !m_app.CanUpgradeBuilding(plot.Id)) return false;
                var building = m_app.UserBuildingsData.BuildingsMap[plot.Id];
                var upgrade = m_app.GetUpgradeBuildingContext(building);
                costs = upgrade.RequirementsModel.Resources;
                command = upgrade.Request;
            }

            if (costs != null)
            {
                if (costs.Any(c => c.Count < c.RequireAmount)) return false;
                if (submit && costs.Count > 0)
                    price = string.Join("+", costs.Select(c => FormattableString.Invariant($"{c.RequireAmount:0.##}{c.ResourceType}")));
            }
            if (!submit) return true;
            m_app.SetCurrentDistrict(plot.DistrictOwner);
            bool newBuild = command != null && plot.Status == PlaceHolderStatus.Unlocked;
            if (command == null)
            {
                if (m_industry != null && plot.Id == m_gateId) m_industry.OpenGate(this);
                else m_app.UnlockPlaceHolder(new UnlockPlaceholderEventArgs(plot.Id));
            }
            else
                m_app.BuildingProcess(command);
            bool accepted = m_app.IsPlotReserved(plot.Id);
            if (accepted && m_stage >= 7 && newBuild) m_rewards?.RecordBuild(costs);
            return accepted;
        }
    }
}
