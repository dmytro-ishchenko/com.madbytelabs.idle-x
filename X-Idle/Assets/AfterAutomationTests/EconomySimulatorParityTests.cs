using System;
using System.Collections.Generic;
using System.IO;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates.Placeholder;
using Data.Enum;
using Data.Events;
using Data.Factory;
using Data.Model;
using Data.Processor;
using Data.Utility;
using NUnit.Framework;
using UnityEngine;

namespace MadByteLabs.After.Automation.Tests
{
    public sealed class EconomySimulatorParityTests
    {
        [Serializable]
        private sealed class VectorFile
        {
            public string scenario_id;
            public Vector[] rows;
        }

        [Serializable]
        private sealed class Vector
        {
            public int second;
            public ActionVector action;
            public bool accepted;
            public ResourceVector stock;
            public ResourceVector capacity;
        }

        [Serializable]
        private sealed class ActionVector
        {
            public string action;
            public string plot;
            public string building;
            public int expected_level;
        }

        [Serializable]
        private sealed class ResourceVector
        {
            public float scrap;
            public float energy;
            public float food;
            public float water;
            public float data;
            public float parts;

            public IEnumerable<(GameResourceType Type, float Amount)> Values()
            {
                yield return (GameResourceType.Scrap, scrap);
                yield return (GameResourceType.Energy, energy);
                yield return (GameResourceType.Food, food);
                yield return (GameResourceType.Water, water);
                yield return (GameResourceType.Data, data);
                yield return (GameResourceType.Parts, parts);
            }
        }

        [Test, Explicit("Requires vectors exported from the versioned Balancing Lab MVP profile.")]
        public void ForegroundTicksAndTransactionsMatchSimulator()
        {
            var fixturePath = Environment.GetEnvironmentVariable("AFTER_ECONOMY_PARITY_VECTORS");
            Assert.That(fixturePath, Is.Not.Null.And.Not.Empty);
            var fixture = JsonUtility.FromJson<VectorFile>(File.ReadAllText(fixturePath));
            Assert.That(fixture.rows, Is.Not.Empty);
            var assets = Resources.Load<AssetLibrary>("AssetLibrary");
            var user = UserData.CreateFresh(assets);
            var factory = new BuildingFactory(assets);
            var processor = new UserDataProcessor();
            processor.Init(assets, user);
            var requirements = Resources.Load<PlaceholderMapTemplate>("PlaceholderMap");
            var second = 0;
            var largestDifference = 0f;
            foreach (var row in fixture.rows)
            {
                Assert.That(row.second, Is.GreaterThanOrEqualTo(second));
                processor.Advance(row.second - second);
                second = row.second;
                var action = row.action;
                if (action != null && !string.IsNullOrEmpty(action.action))
                {
                    var accepted = Apply(user, factory, assets, requirements, action);
                    // These balance vectors compare fully built configurations.
                    user.UserBuildingsData.CompleteDue(long.MaxValue);
                    Assert.That(accepted, Is.EqualTo(row.accepted), $"Action {action.action} at {second}s");
                }

                var capacities = new Dictionary<GameResourceType, float>();
                foreach (var (resource, capacity) in processor.Advance(0))
                    capacities.Add(resource.GameResourceType, capacity);

                foreach (var (type, expected) in row.capacity.Values())
                    Assert.That(capacities[type], Is.EqualTo(expected).Within(0.001f), $"Capacity {type} at {second}s");
                foreach (var (type, expected) in row.stock.Values())
                {
                    var actual = user.UserResources.GetGameResourceValue(type);
                    largestDifference = Math.Max(largestDifference, Math.Abs(actual - expected));
                    Assert.That(actual, Is.EqualTo(expected).Within(0.005f), $"Stock {type} at {second}s");
                }
            }

            TestContext.WriteLine($"Scenario {fixture.scenario_id}: {fixture.rows.Length} vectors, " +
                                  $"maximum absolute stock difference {largestDifference}.");
        }

        private static bool Apply(UserData user, BuildingFactory factory, AssetLibrary assets,
            PlaceholderMapTemplate requirements, ActionVector action)
        {
            switch (action.action)
            {
                case "build":
                    var type = action.building switch
                    {
                        "energy_farm" => BuildingType.EnergyFarm,
                        "scrap_yard" => BuildingType.ScrapYard,
                        "warehouse" => BuildingType.Warehouse,
                        "workshop" => BuildingType.Workshop,
                        "water_extractor" => BuildingType.WaterExtractor,
                        "greenhouse" => BuildingType.Greenhouse,
                        "radio_tower" => BuildingType.RadioTower,
                        _ => throw new ArgumentException(action.building)
                    };
                    Assert.That(assets.TryGetBuildingTemplateByType(type, out var template), Is.True);
                    var plot = user.UserPlaceHolderData.PlaceHolderDataMap[action.plot];
                    return factory.TryCreateBuilding(plot.DistrictOwner, user,
                        new BuildingProcessEventArgs(action.plot, template.Id, BuildingActionType.CreateBuildingRequest),
                        out _);
                case "upgrade":
                    var target = user.UserPlaceHolderData.PlaceHolderDataMap[action.plot];
                    return factory.TryUpgradeBuilding(user,
                        new BuildingProcessEventArgs(target, action.expected_level), out _);
                case "clear":
                    return DataUtility.TryUnlockPlaceHolder(action.plot, requirements, user);
                default:
                    throw new ArgumentException(action.action);
            }
        }
    }
}
