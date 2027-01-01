using System;
using System.Collections.Generic;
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
        private readonly List<PlotWorkView> m_plotWork = new();

        public Environment(IApplicationData data)
        {
            m_applicationData = data;
            data.OnConstructionChanged += SyncPlotWork;
            data.OnBuildingCreated += OnBuildingChanged;
            data.OnBuildingUpgradeStarted += PlayConstruction;
            data.OnBuildingDeleted += OnBuildingDeleted;
            data.OnPlaceHolderStatusChanged += OnPlotChanged;
            data.OnProgressReset += RefreshDistrict;
            data.OnAppStatusChanged += RestoreOfflineChanges;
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

        public void ClearDistrict()
        {
            ClearPlotWork();
            m_sceneController = null;
        }

        private void OnPlotChanged(PlaceholderModel plot) => ShowPlot(plot, animate: true);

        private void ShowPlot(PlaceholderModel plot, bool animate)
        {
            if (plot.DistrictOwner == m_district && m_sceneController is IWorldPlotController world)
            {
                var anchor = world.GetPlaceholderTransform(plot.Id)?.GetComponent<PlaceHolder>();
                BuildingEffects.StopDismantle(anchor);
                // The anchor still holds the old visuals until ShowPlot applies the paid unlock.
                if (animate && plot.Status == PlaceHolderStatus.Unlocked && anchor && anchor.Rubble is { Length: > 0 })
                    Resources.Load<BuildingEffects>(nameof(BuildingEffects))?.ClearRubble(anchor);
                world.ShowPlot(plot);
            }
        }

        private void RestoreOfflineChanges(AppStatus status)
        {
            if (status != AppStatus.Resuming || m_sceneController == null)
                return;

            foreach (var id in m_applicationData.GetOfflineReward().ChangedPlots)
            {
                var plot = m_applicationData.UserPlaceHolderData[id];
                if (plot.DistrictOwner != m_district)
                    continue;

                ShowPlot(plot, animate: false);
                OnBuildingChanged(m_applicationData.UserBuildingsData.BuildingsMap[id]);
            }
            SyncPlotWork();
        }

        private void RefreshDistrict()
        {
            ClearPlotWork();
            if (m_sceneController is IWorldPlotController)
                foreach (var plot in m_applicationData.UserPlaceHolderData.Values)
                    ShowPlot(plot, animate: false);
            if (m_sceneController == null)
                return;

            var buildings = m_applicationData.UserBuildings;
            m_sceneController.InitContent(m_district, buildings, m_factory);
            foreach (var building in buildings)
                PlayConstruction(building);
            SyncPlotWork();
        }

        private void ClearPlotWork()
        {
            foreach (var view in m_plotWork)
                if (view)
                    view.Remove();
            m_plotWork.Clear();
        }

        private void SyncPlotWork()
        {
            if (m_sceneController == null)
                return;

            // Buildings own assembly and scaffold effects. Empty plots and reservations
            // need a separate visual that survives without a BuildingView.
            for (int i = m_plotWork.Count - 1; i >= 0; i--)
            {
                var view = m_plotWork[i];
                if (view && view.IsCurrent)
                    continue;

                if (view)
                    view.Remove();
                m_plotWork.RemoveAt(i);
            }

            foreach (var job in m_applicationData.QueuedJobs)
                ShowPlotWork(job);
            foreach (var job in m_applicationData.ActiveJobs)
                if (job.Kind == ConstructionJobKind.ClearRubble)
                    ShowPlotWork(job);
        }

        private void ShowPlotWork(ConstructionJob job)
        {
            if (job.DistrictOwner != m_district || m_plotWork.Exists(view => view.Job == job))
                return;

            var plot = GetPlaceholderTransform(job.PlotId)?.GetComponent<PlaceHolder>();
            var effects = Resources.Load<BuildingEffects>(nameof(BuildingEffects));
            if (plot && effects)
                m_plotWork.Add(effects.ShowPlotWork(plot, job, m_applicationData));
        }

        private void OnBuildingChanged(BuildingModel model)
        {
            if (model.DistrictOwner != m_district || m_sceneController == null)
            {
                return;
            }

            m_sceneController.CreateBuilding(model, m_factory);
            PlayConstruction(model);
        }

        private void OnBuildingDeleted(BuildingModel model)
        {
            if (model.DistrictOwner != m_district || m_sceneController == null)
                return;

            // Keep only the artwork for the animation. The lot becomes available immediately.
            var plot = GetPlaceholderTransform(model.Id)?.GetComponent<PlaceHolder>();
            if (plot && plot.View != null)
                Resources.Load<BuildingEffects>(nameof(BuildingEffects))?.Dismantle(plot);

            m_sceneController.CreateBuilding(model, m_factory);
        }

        private void PlayConstruction(BuildingModel model)
        {
            if (!model.IsBusy || model.DistrictOwner != m_district)
            {
                return;
            }

            var plot = GetPlaceholderTransform(model.Id)?.GetComponent<PlaceHolder>();
            if (plot && plot.View is BuildingView view)
            {
                view.PlayConstruction(model, plot.Type == PlaceHolderType.Core,
                    () => model.CompletesAtUtcMs - m_applicationData.UtcMilliseconds);
            }
        }
    }
}
