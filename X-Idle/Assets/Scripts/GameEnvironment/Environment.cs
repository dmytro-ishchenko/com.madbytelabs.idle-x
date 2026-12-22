using System;
using Common;
using Common.Pattern.BobbleEvent;
using Data;
using Data.Enum;
using Data.Events;
using Data.Model;
using GameEnvironment.Controller;
using GameEnvironment.Factory;
using GameEnvironment.View;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameEnvironment
{
    internal class Environment : BobbleDispatcher, IEnvironment
    {
        private readonly IApplicationData m_applicationData;
        private readonly IEnvironmentFactory m_factory = new EnvironmentFactory();
        private ISceneController m_sceneController;
        private DistrictName m_district;

        public Environment(IApplicationData data)
        {
            m_applicationData = data;
            data.OnBuildingCreated += OnBuildingChanged;
            data.OnBuildingUpgraded += model => PlayConstruction(model, upgrade: true);
            data.OnBuildingDeleted += OnBuildingChanged;
            data.OnPlaceHolderStatusChanged += OnPlotChanged;
            data.OnProgressReset += RefreshDistrict;
            Subscribe<BuildingRequestEventArgs>(args => OnBuildingActionRequest?.Invoke(args));
        }

        public event Action<BuildingRequestEventArgs> OnBuildingActionRequest;

        public Transform GetPlaceholderTransform(string id) => m_sceneController?.GetPlaceholderTransform(id);

        public bool HasDistrictController(Scene scene) => scene.GetComponent<ISceneController>() != null;

        public void BindDistrict(Scene scene, DistrictName district)
        {
            m_sceneController = scene.GetComponent<ISceneController>();
            m_district = district;
            m_applicationData.SetCurrentDistrict(district);
            RefreshDistrict();
            m_sceneController.Node.SetDispatcher(this);
        }

        public void ClearDistrict() => m_sceneController = null;

        private void OnPlotChanged(PlaceholderModel plot)
        {
            if (plot.DistrictOwner == m_district && m_sceneController is IWorldPlotController world)
                world.ShowPlot(plot);
        }

        private void RefreshDistrict()
        {
            if (m_sceneController is IWorldPlotController)
                foreach (var plot in m_applicationData.UserPlaceHolderData.Values)
                    OnPlotChanged(plot);
            m_sceneController?.InitContent(m_district, m_applicationData.UserBuildings, m_factory);
        }

        private void OnBuildingChanged(BuildingModel model)
        {
            if (model.DistrictOwner != m_district || m_sceneController == null)
            {
                return;
            }

            m_sceneController.CreateBuilding(model, m_factory);
            if (model.Template.BuildingContext.BuildingType != BuildingType.DestroyedBuilding)
            {
                PlayConstruction(model, upgrade: false);
            }
        }

        // Loading and resetting a district also create views, but only completed actions animate.
        private void PlayConstruction(BuildingModel model, bool upgrade)
        {
            if (model.DistrictOwner != m_district)
            {
                return;
            }

            var plot = GetPlaceholderTransform(model.Id)?.GetComponent<PlaceHolder>();
            if (plot && plot.View is BuildingView view)
            {
                view.PlayConstruction(upgrade, plot.Type == PlaceHolderType.Core);
            }
        }
    }
}
