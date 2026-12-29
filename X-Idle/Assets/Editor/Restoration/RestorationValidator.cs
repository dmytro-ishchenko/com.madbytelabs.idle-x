using System;
using System.Collections.Generic;
using System.Linq;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.ContentLibrary.Templates.Placeholder;
using Data.Enum;
using Data.Model;
using Data.Restoration;
using Data.Processor;
using Data.Utility;
using UnityEditor;
using UnityEngine;

namespace After.Restoration.Editor
{
    public sealed class RestorationValidator
    {
        public const string CatalogPath = "Assets/AssetDataBase/Restoration/RestorationCatalog.asset";

        private readonly AssetLibrary m_assets = Resources.Load<AssetLibrary>("AssetLibrary");
        private readonly ConstructionBalanceTemplate m_work = Resources.Load<ConstructionBalanceTemplate>("ConstructionBalance");
        private readonly PlaceholderMapTemplate m_sites = Resources.Load<PlaceholderMapTemplate>("PlaceholderMap");
        private readonly List<string> m_errors = new();
        private readonly HashSet<string> m_ids = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<UnlockKind, int> m_unlocked = new();
        private readonly HashSet<ModifierKind> m_modifiers = new();
        private int m_storagePercent;
        private long m_offlineSeconds = UserDataProcessor.OfflineLimitSeconds;
        private string m_path;

        private RestorationValidator() { }

        [MenuItem("Tools/A.F.T.E.R./Restoration/Validate catalog")]
        public static void ValidateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<RestorationCatalog>(CatalogPath);
            var errors = Check(catalog);
            if (errors.Count == 0)
                Debug.Log($"Restoration v{catalog.ContentVersion} passed validation ({catalog.Objectives.Length} objectives).", catalog);
            else
                Debug.LogError(string.Join("\n", errors), catalog);
        }

        public static IReadOnlyList<string> Check(RestorationCatalog catalog)
        {
            var validator = new RestorationValidator();
            validator.Validate(catalog);
            return validator.m_errors;
        }

        private void Error(string message) => m_errors.Add($"{m_path} — {message}");

        private void Validate(RestorationCatalog catalog)
        {
            m_path = "Restoration";
            if (!catalog || !m_assets || !m_work || !m_sites)
            {
                Error("Missing catalog, asset library, construction balance or plot map.");
                return;
            }

            if (catalog.SchemaVersion != RestorationCatalog.CurrentSchema || catalog.ContentVersion < 1)
                Error("Unsupported schema or invalid content version.");
            if (catalog.Objectives == null || catalog.Objectives.Length == 0)
            {
                Error("Missing objectives.");
                return;
            }

            m_unlocked[UnlockKind.MinimumCrews] = m_work.CrewCount;
            m_unlocked[UnlockKind.MinimumQueueSlots] = m_work.QueueCapacity;
            // A single ordered chain rules out cycles, missing prerequisites and forks.
            for (int i = 0; i < catalog.Objectives.Length; i++)
            {
                var item = catalog.Objectives[i];
                m_path = $"Restoration[{i}] '{item?.Id}'";
                if (item == null)
                {
                    Error("Missing objective.");
                    continue;
                }

                Reserve(item.Id);
                if (i == 0 ? !string.IsNullOrEmpty(item.PreviousId) :
                    string.IsNullOrEmpty(item.PreviousId) || item.PreviousId != catalog.Objectives[i - 1]?.Id)
                    Error("Invalid predecessor or cycle. Reference only the immediately preceding objective.");
                if (string.IsNullOrWhiteSpace(item.Title) || string.IsNullOrWhiteSpace(item.Description))
                    Error("Missing title or description.");
                if (item.TargetSeconds <= 0)
                    Error("Invalid pacing target.");

                int conditions = CheckBuildings(item.Buildings) + CheckTerritory(item.Territory) +
                    CheckResources(item.Stock, "Stock") + CheckResources(item.Produced, "Produced", true) +
                    CheckResources(item.Delivery, "Delivery");
                if (conditions == 0)
                    Error("Missing conditions or delivery.");
                CheckReward(item.Reward);
            }
        }

        private void Reserve(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Any(char.IsWhiteSpace) || !m_ids.Add(id))
                Error($"Missing, malformed or duplicate ID '{id}'.");
        }

        private static int Copies(BuildingTemplate building)
        {
            var rule = building.BuildingContext.DuplicateModel;
            return rule is { CanDuplicate: true } ? rule.MaxDuplicateAmount : 1;
        }

        private int CheckBuildings(BuildingCondition[] conditions)
        {
            var types = new HashSet<BuildingType>();
            foreach (var entry in conditions ?? Array.Empty<BuildingCondition>())
            {
                if (entry == null || entry.Building == BuildingType.DestroyedBuilding ||
                    !m_assets.TryGetBuildingTemplateByType(entry.Building, out var building))
                    Error($"Unknown or unavailable building '{entry?.Building}'.");
                else if (!types.Add(entry.Building) || entry.Count < 1 || entry.Count > Copies(building) ||
                         entry.Level < 1 || entry.Level > building.BuildingContext.MaxLevel)
                    Error($"Duplicate building or impossible level/count for {entry.Building}.");
            }
            return types.Count;
        }

        private int CheckTerritory(TerritoryCondition[] conditions)
        {
            var keys = new HashSet<(DistrictName, string)>();
            foreach (var entry in conditions ?? Array.Empty<TerritoryCondition>())
            {
                if (entry == null || entry.District is not (DistrictName.CityCore or DistrictName.Ironworks) ||
                    !m_assets.TryGetDistrict(entry.District, out var district) || !district)
                {
                    Error($"Unknown or inaccessible district '{entry?.District}'.");
                    continue;
                }

                if (!keys.Add((entry.District, entry.PlotId ?? "")))
                    Error("Duplicate territory condition.");
                if (entry.Check == TerritoryCheck.DistrictAccess && string.IsNullOrEmpty(entry.PlotId))
                    continue;

                var site = district.SceneBuildings.Find(p => p.Id == entry.PlotId);
                if (entry.Check != TerritoryCheck.OpenPlot || string.IsNullOrWhiteSpace(entry.PlotId) || site == null ||
                    !m_sites.TryGetRequirementsByType(site.PlaceHolderType, out var terms) || terms == null ||
                    !m_work.TryGetClearSeconds(new PlaceholderModel(site.Id, entry.District, site.BuildingTemplateId,
                        site.PlaceHolderStatus, site.PlaceHolderType), out _))
                    Error($"Unknown or unusable plot '{entry.PlotId}' in {entry.District}.");
            }
            return keys.Count;
        }

        private int CheckResources(ResourceAmount[] amounts, string field, bool lifetime = false)
        {
            var seen = new HashSet<GameResourceType>();
            foreach (var entry in amounts ?? Array.Empty<ResourceAmount>())
            {
                if (entry == null || entry.Resource is not (GameResourceType.Scrap or GameResourceType.Energy or
                    GameResourceType.Food or GameResourceType.Water or GameResourceType.Data or GameResourceType.Parts) ||
                    !m_assets.TryGetGameResource(entry.Resource, out var resource) || !resource ||
                    !m_assets.TryGetBuildingTemplateByResourceType(entry.Resource, out var producer))
                {
                    Error($"{field} contains an unknown or non-producing resource '{entry?.Resource}'.");
                    continue;
                }

                if (entry.Amount <= 0 || !seen.Add(entry.Resource))
                    Error($"{field} has a duplicate resource or invalid amount for {entry.Resource}.");
                if (lifetime)
                    continue;

                // Optimistic upper bound only. Full route feasibility is covered by the separate audit.
                if (!m_assets.TryGetBuildingTemplateByType(BuildingType.Warehouse, out var warehouse))
                {
                    Error("Missing Warehouse template.");
                    continue;
                }
                long capacity = DataUtility.GetCapacity(resource, warehouse.BuildingContext.MaxLevel);
                capacity = capacity * Copies(warehouse) * Copies(producer) * (100 + m_storagePercent) / 100;
                if (entry.Amount > capacity)
                    Error($"{field} exceeds maximum capacity for {entry.Resource} ({capacity}).");
            }
            return seen.Count;
        }

        private void CheckReward(RestorationReward reward)
        {
            if (reward == null)
            {
                Error("Missing reward.");
                return;
            }

            Reserve(reward.Id);
            if (string.IsNullOrWhiteSpace(reward.Description))
                Error("Missing reward description.");
            var modifiers = reward.Modifiers ?? Array.Empty<RestorationModifier>();
            var unlocks = reward.Unlocks ?? Array.Empty<RestorationUnlock>();
            if (modifiers.Length + unlocks.Length == 0)
                Error("Empty reward.");

            var kinds = new HashSet<ModifierKind>();
            foreach (var modifier in modifiers)
            {
                if (modifier == null || !Enum.IsDefined(typeof(ModifierKind), modifier.Kind) ||
                    modifier.Value <= 0 || !kinds.Add(modifier.Kind) ||
                    (modifier.Kind != ModifierKind.OfflineHoursAdded && !m_modifiers.Add(modifier.Kind)))
                {
                    Error("Invalid or duplicate modifier.");
                    continue;
                }

                if (modifier.Kind == ModifierKind.OfflineHoursAdded)
                {
                    m_offlineSeconds += modifier.Value * 3600L;
                    if (m_offlineSeconds > int.MaxValue)
                        Error("Offline hours overflow seconds.");
                    continue;
                }
                if ((modifier.Kind is ModifierKind.RecipeWaterSavingPercent or ModifierKind.NewBuildingDiscountPercent)
                    && modifier.Value >= 100)
                    Error("Discount must leave a positive cost.");
                if (modifier.Value > int.MaxValue - 100)
                    Error("Percentage overflows the base rate.");
                else if (modifier.Kind == ModifierKind.StoragePercent)
                    m_storagePercent = modifier.Value;
            }

            var grants = new HashSet<UnlockKind>();
            foreach (var unlock in unlocks)
            {
                if (unlock == null || !grants.Add(unlock.Kind) ||
                    unlock.Value <= m_unlocked.GetValueOrDefault(unlock.Kind) ||
                    unlock.Value > (unlock.Kind switch
                    {
                        UnlockKind.MinimumCrews => 3,
                        UnlockKind.MinimumQueueSlots => 2,
                        UnlockKind.RestoredHeadquarters or UnlockKind.Archive => 1,
                        _ => 0
                    }))
                    Error($"Invalid, duplicate or ineffective unlock '{unlock?.Kind}'.");
                else
                    m_unlocked[unlock.Kind] = unlock.Value;
            }
        }
    }
}
