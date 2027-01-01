using System;
using System.IO;
using System.Linq;
using After.Restoration.Editor;
using Data.Enum;
using Data.Restoration;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class RestorationCatalogTests
    {
        private RestorationCatalog m_catalog;
        private RestorationObjective[] Goals => m_catalog.Objectives;

        [SetUp]
        public void CloneCatalog()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RestorationCatalog>(RestorationValidator.CatalogPath);
            Assert.That(asset, Is.Not.Null);
            m_catalog = Object.Instantiate(asset);
        }

        [TearDown]
        public void CleanUp() => Object.DestroyImmediate(m_catalog);

        private void Reject(string reason)
        {
            var errors = RestorationValidator.Check(m_catalog);
            Assert.That(errors.Any(e => e.Contains(reason)), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void GameAndInspectorUseTheSameCatalog()
        {
            Assert.That(RestorationCatalog.Load(), Is.SameAs(
                AssetDatabase.LoadAssetAtPath<RestorationCatalog>(RestorationValidator.CatalogPath)));
            Assert.That(Resources.Load<TextAsset>("Restoration/Story"), Is.Not.Null);
        }

        [Test]
        public void CatalogMatchesTheAuditedSequence()
        {
            Assert.That(RestorationValidator.Check(m_catalog), Is.Empty);
            CollectionAssert.AreEqual(Enumerable.Range(1, 10).Select(i => i.ToString()), Goals.Select(g => g.Id));
            Assert.That(m_catalog.ContentVersion, Is.EqualTo(2));
            CollectionAssert.AreEqual(new[] { BuildingType.WaterExtractor, BuildingType.Greenhouse },
                Goals[2].Buildings.Select(b => b.Building));
            Assert.That(Goals[2].Buildings.All(b => b.Level == 3 && b.Count == 1), Is.True);
            Assert.That(Goals[2].Stock.Single().Amount, Is.EqualTo(50));
            Assert.That(Goals[2].Delivery.Single(d => d.Resource == GameResourceType.Food).Amount, Is.EqualTo(50));
            var gate = Goals[4].Territory.Single();
            Assert.That(gate.District, Is.EqualTo(DistrictName.Ironworks));
            Assert.That(gate.PlotId, Is.EqualTo("8df548e0311657061adbf97"));
            Assert.That(Goals[4].Delivery, Is.Empty);
            Assert.That(Goals[4].Stock, Is.Empty);
            Assert.That(Goals[5].Buildings.Single().Count, Is.EqualTo(2));
            Assert.That(Goals[5].Produced.Single().Resource, Is.EqualTo(GameResourceType.Parts));
            Assert.That(Goals[5].Produced.Single().Amount, Is.EqualTo(1200));
            Assert.That(Goals[6].Territory.Count(t => t.Check == TerritoryCheck.OpenPlot), Is.EqualTo(2));
            Assert.That(Goals[9].Produced.Single().Resource, Is.EqualTo(GameResourceType.Scrap));
            Assert.That(Goals[9].Produced.Single().Amount, Is.EqualTo(120000));
            CollectionAssert.AreEqual(new[] { 1, 3 }, Goals.SelectMany(g => g.Reward.Modifiers)
                .Where(m => m.Kind == ModifierKind.OfflineHoursAdded).Select(m => m.Value));
            CollectionAssert.AreEqual(new[] { 2, 3 }, Goals.SelectMany(g => g.Reward.Unlocks)
                .Where(u => u.Kind == UnlockKind.MinimumCrews).Select(u => u.Value));
            Assert.That(Goals[4].Reward.Unlocks.Single().Kind, Is.EqualTo(UnlockKind.MinimumQueueSlots));
            Assert.That(Goals[4].Reward.Unlocks.Single().Value, Is.EqualTo(2));
        }

        [TestCase("RestorationAudit.csv")]
        [TestCase("RestorationAuditV2.csv")]
        public void ReferenceDeliveriesMatchTheUnityAudit(string file)
        {
            var rows = File.ReadAllLines(Path.Combine("..", "Docs", file));
            int column = Array.IndexOf(rows[0].Split(','), "delivery");
            Assert.That(column, Is.GreaterThanOrEqualTo(0));
            Assert.That(rows.Length, Is.EqualTo(Goals.Length + 1));
            for (int i = 0; i < Goals.Length; i++)
            {
                var expected = rows[i + 1].Split(',')[column].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var actual = Goals[i].Delivery.Select(d => $"{d.Amount}{d.Resource}");
                CollectionAssert.AreEquivalent(expected, actual, $"Delivery for {Goals[i].Title}");
            }
        }

        [Test]
        public void PricesCanChangeAndProductionCanExceedStorage()
        {
            Goals[5].Delivery[0].Amount = 15;
            Goals[5].Produced[0].Amount = 1000000;
            Assert.That(RestorationValidator.Check(m_catalog), Is.Empty);
        }

        [Test]
        public void RejectsUnknownSchemaAndInvalidContentVersion()
        {
            m_catalog.SchemaVersion++;
            Reject("schema");
            m_catalog.SchemaVersion--;
            m_catalog.ContentVersion = 0;
            Reject("content version");
        }

        [Test]
        public void RejectsEmptyCatalogAndMissingRows()
        {
            Goals[3] = null;
            Reject("Missing objective");
            m_catalog.Objectives = Array.Empty<RestorationObjective>();
            Reject("Missing objectives");
        }

        [Test]
        public void RejectsDuplicateObjectiveAndRewardIds()
        {
            Goals[1].Reward.Id = Goals[0].Reward.Id.ToUpperInvariant();
            Reject("duplicate ID");
            Goals[1].Reward.Id = "unique";
            Goals[2].Id = Goals[1].Id;
            Reject("duplicate ID");
        }

        [TestCase(0, "10")]
        [TestCase(3, "4")]
        [TestCase(3, "5")]
        [TestCase(3, "missing")]
        [TestCase(3, "1")]
        [TestCase(3, "")]
        public void RejectsCyclesAndBrokenChains(int index, string previous)
        {
            Goals[index].PreviousId = previous;
            Reject("predecessor");
        }

        [Test]
        public void RejectsMissingTextAndEmptyConditions()
        {
            Goals[0].Title = " ";
            Goals[1].Description = "";
            Goals[2].Reward.Description = null;
            Goals[3].Buildings = null;
            Goals[3].Delivery = null;
            Assert.That(RestorationValidator.Check(m_catalog), Has.Count.EqualTo(4));
        }

        [TestCase((BuildingType)999, 1, 1)]
        [TestCase(BuildingType.DestroyedBuilding, 1, 1)]
        [TestCase(BuildingType.Warehouse, 1, 3)]
        [TestCase(BuildingType.RadioTower, 6, 1)]
        [TestCase(BuildingType.MainBuilding, 1, 2)]
        [TestCase(BuildingType.EnergyFarm, 0, 1)]
        public void RejectsImpossibleBuildings(BuildingType type, int level, int count)
        {
            Goals[5].Buildings[0] = new BuildingCondition { Building = type, Level = level, Count = count };
            Reject("building");
        }

        [TestCase(DistrictName.CityCore, "8df548e0311657061adbf97")]
        [TestCase(DistrictName.Ironworks, "missing")]
        [TestCase(DistrictName.Ironworks, "8df548e031164b22808b594")]
        [TestCase(DistrictName.Ironworks, "")]
        public void RequiresPaidSiteInTheNamedDistrict(DistrictName district, string plotId)
        {
            var gate = Goals[4].Territory.Single();
            gate.District = district;
            gate.PlotId = plotId;
            Reject("plot");
        }

        [Test]
        public void RejectsInaccessibleDistrict()
        {
            Goals[6].Territory[0].District = DistrictName.Ashfield;
            Reject("district");
        }

        [TestCase(GameResourceType.None, 60)]
        [TestCase(GameResourceType.StorageBonus, 2)]
        [TestCase(GameResourceType.Scrap, 0)]
        [TestCase(GameResourceType.Scrap, -1)]
        [TestCase(GameResourceType.Data, 1000000)]
        public void RejectsInvalidPayments(GameResourceType type, int amount)
        {
            Goals[1].Delivery[0] = new ResourceAmount { Resource = type, Amount = amount };
            Reject("Delivery");
        }

        [Test]
        public void RejectsDuplicateChargesAndInvalidChecks()
        {
            Goals[2].Delivery[1].Resource = GameResourceType.Food;
            Goals[2].Stock[0].Amount = 0;
            Goals[5].Produced[0].Amount = -1;
            Reject("Delivery");
            Reject("Stock");
            Reject("Produced");
        }

        [TestCase(ModifierKind.OfflineHoursAdded, int.MaxValue)]
        [TestCase(ModifierKind.NewBuildingDiscountPercent, 100)]
        [TestCase(ModifierKind.RecipeWaterSavingPercent, 110)]
        [TestCase(ModifierKind.EnergyProductionPercent, 0)]
        [TestCase((ModifierKind)999, 10)]
        public void RejectsUnusableModifiers(ModifierKind kind, int value)
        {
            Goals[0].Reward.Modifiers[0] = new RestorationModifier { Kind = kind, Value = value };
            Reject("Restoration[0]");
        }

        [TestCase(UnlockKind.MinimumCrews, 2)]
        [TestCase(UnlockKind.MinimumCrews, 4)]
        [TestCase(UnlockKind.MinimumQueueSlots, 3)]
        [TestCase(UnlockKind.Archive, 2)]
        [TestCase((UnlockKind)999, 1)]
        public void RejectsRedundantOrInvalidEntitlements(UnlockKind kind, int value)
        {
            Goals[7].Reward.Unlocks[0] = new RestorationUnlock { Kind = kind, Value = value };
            Reject("ineffective unlock");
        }

        [Test]
        public void RejectsEmptyRewards()
        {
            Goals[0].Reward.Modifiers = null;
            Reject("Empty reward");
        }
    }
}
