using System;
using System.Collections.Generic;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using Data.Model;
using GameEnvironment.Factory;
using UnityEngine;

namespace GameEnvironment.Controller
{
    // Districts with world-space controls own the vacant and blocked plot visuals.
    public interface IWorldPlotController : ISceneController
    {
        System.Threading.Tasks.Task<bool> FocusBuilding(string id, Func<bool> cancelled);
        void ShowPlot(PlaceholderModel plot);
        Func<bool> InputBlocked { get; set; }
    }

    public interface ISceneController : IMonoNode
    {
        event Action OnSceneInitialized;

        void InitContent(DistrictName currentDistrict, IList<BuildingModel> userBuildings, IEnvironmentFactory factory);
        void CreateBuilding(BuildingModel model, IEnvironmentFactory factory);
        Transform GetPlaceholderTransform(string id);
    }
}
