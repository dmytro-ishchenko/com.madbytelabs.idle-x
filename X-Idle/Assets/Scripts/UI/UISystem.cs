using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using System.Linq;
using System.Threading.Tasks;
using Common;
using Common.Enum;
using Common.Pattern.BobbleEvent;
using Data;
using Data.Enum;
using Data.Events;
using Data.Model;
using Data.Model.Popup;
using GameEnvironment;
using GameEnvironment.Controller;
using GameEnvironment.View;
using SceneLoader;
using UI.Controller;
using UI.Enum;
using UI.Event;
using UI.Event.Context;
using Sound;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UI
{
    internal class UISystem : BobbleDispatcher, IUISystem
    {
        public UISystem(IApplicationData data, IEnvironment environment, IAppSceneLoader sceneLoader)
        {
            m_applicationData = data;
            m_environment = environment;
            m_sceneLoader = sceneLoader;

            m_environment.OnBuildingActionRequest += OnBuildingActionRequestHandler;

            Subscribe<BuildingProcessEventArgs>(BuildingProcessHandler);
            Subscribe<SelectPlaceHolderEventArgs>(SelectPlaceHolderHandler);
            Subscribe<UnlockPlaceholderEventArgs>(UnlockPlaceholderHandler);
            Subscribe<ShowBuildingsInfoEventArgs>(ShowBuildingsInfoHandler);
            Subscribe<ShowUpgradeBuildingEventArgs>(ShowUpgradeBuildingHandler);
            Subscribe<ResetProgressEventArgs>(ResetProgressEventHandler);
            Subscribe<OpenResourcesInfoEventArgs>(OpenResourcesInfoEventHandler);
            Subscribe<ShowPopupEventArgs>(ShowPopupEventHandler);
            Subscribe<OpenDistrictInfoEventArgs>(OpenDistrictInfoEventHandler);
            Subscribe<OpenBalanceEventArgs>(_ => OpenBuildingList(PopupType.ResourceBalance));
            Subscribe<OpenBuildingsEventArgs>(_ => OpenBuildingList(PopupType.Buildings));
            Subscribe<OpenCityInfoEventArgs>(OpenCityInfoEventHandler);
            Subscribe<OpenMapEventArgs>(args =>
            {
                if (m_currentDistrict.HasValue)
                    _ = NavigateFromUI(null);
            });
        }


        private Scene m_contentScene;
        private DistrictName? m_currentDistrict;
        private bool m_navigating;

        private void ShowPopupEventHandler(ShowPopupEventArgs args)
        {
            if (args.Context is ShowBuildingContext building && building.PopupType == PopupType.ConfirmDismantle)
            {
                m_gameUIController.PopupManager.ShowPopup(new ShowBuildingContext(building.PopupType,
                    building.BuildingModel, m_applicationData));
                return;
            }
            m_gameUIController.PopupManager.ShowPopup(args.Context);
        }

        private readonly IApplicationData m_applicationData;
        private readonly IEnvironment m_environment;
        private readonly IAppSceneLoader m_sceneLoader;
        private IGameUIController m_gameUIController;

        private void InitControllers()
        {
            m_gameUIController.UpdateUserInfo(m_applicationData.UserResources);
            var activePlots = m_applicationData.UserPlaceHolderData.Values
                .Where(plot => plot.DistrictOwner == m_currentDistrict)
                .ToDictionary(plot => plot.Id);

            foreach (var plot in activePlots.Values)
                plot.SetTransform(m_environment.GetPlaceholderTransform(plot.Id));

            m_gameUIController.InitPlaceHoldersView(activePlots, m_applicationData, OpenWorkQueue);
            var cityTarget = m_currentDistrict.HasValue ? null :
                m_contentScene.GetComponent<IMapController>()?.GetDistrictTarget(DistrictName.CityCore);
            m_gameUIController.PopupManager.Restoration.Navigate = OpenRestorationTarget;
            m_gameUIController.BindTutorial(m_applicationData, m_currentDistrict, cityTarget);
        }

        private void OnPlaceHolderStatusChangedHandler(PlaceholderModel model)
        {
            if (!m_navigating && model.DistrictOwner == m_currentDistrict)
            {
                // Construction and demolition replace the model but keep the same world anchor.
                model.SetTransform(m_environment.GetPlaceholderTransform(model.Id));
                m_gameUIController.UpdatePlaceHoldersView(model);
            }
        }

        private void OnUserResourcesChangedHandler(UserResources data)
        {
            m_gameUIController.UpdateUserInfo(data);
        }


        private void OnBuildingActionRequestHandler(BuildingRequestEventArgs args)
        {
            if (m_navigating ||
                !m_applicationData.UserPlaceHolderData.TryGetValue(args.BuildingId, out var plot) ||
                plot.DistrictOwner != m_currentDistrict)
                return;
            if (m_applicationData.IsPlotReserved(plot.Id))
            {
                OpenWorkQueue();
                return;
            }
            if (plot.Status != PlaceHolderStatus.Occupied)
            {
                SelectPlaceHolderHandler(new SelectPlaceHolderEventArgs(plot.Id, plot.Status));
                return;
            }
            if (!m_applicationData.UserBuildingsData.TryGetBuildingModel(args.BuildingId, out BuildingModel buildingModel) || buildingModel.IsBusy)
                return;
            m_gameUIController.PopupManager.ShowPopup(new ShowBuildingContext(PopupType.SelectBuilding, buildingModel));
        }

        private void ShowBuildingsInfoHandler(ShowBuildingsInfoEventArgs args)
        {
            m_gameUIController.PopupManager.ShowPopup(new ShowSelectBuildingInfoContext(PopupType.BuildingInfo,
                m_applicationData, args.BuildingModel.Id, args.BuildingModel.Template.BuildingContext.BuildingType));
        }


        private void ShowUpgradeBuildingHandler(ShowUpgradeBuildingEventArgs args)
        {
            m_gameUIController.PopupManager.ShowPopup(new ShowUpgradeBuildingContext(PopupType.UpgradeBuilding,
                m_applicationData.GetUpgradeBuildingContext(args.BuildingModel),
                args.BuildingModel.Template.BuildingContext.BuildingType));
        }

        private int m_pauseVersion;
        private bool m_visiting;
        private bool m_interruptedVisit;
        private bool m_resumePending;

        private void OpenWorkQueue()
        {
            if (!m_gameUIController.PopupManager.IsPopupOpen)
                OpenBuildingList(PopupType.WorkQueue);
        }

        private void OpenBuildingList(PopupType type)
        {
            if (m_navigating || m_visiting || m_applicationData.AppStatus != AppStatus.Running)
                return;
            m_gameUIController.PopupManager.ShowPopup(new ShowBuildingListContext(type, m_applicationData,
                building => _ = VisitBuilding(building, type == PopupType.WorkQueue)));
        }

        private void OpenRestorationTarget(RestorationView view)
        {
            if (view.Queue || view.Buildings)
                OpenBuildingList(view.Queue ? PopupType.WorkQueue : PopupType.Buildings);
            else if (view.Target != null)
                _ = VisitBuilding(view.Target, false, view.Create);
        }

        private async Task VisitBuilding(BuildingModel building, bool focusOnly, BuildingType? create = null)
        {
            if (m_visiting || m_navigating || !m_applicationData.CanEnterDistrict(building.DistrictOwner))
                return;

            var manager = m_gameUIController.PopupManager;
            int version = m_pauseVersion;
            bool Cancelled() => version != m_pauseVersion || !manager ||
                m_applicationData.AppStatus != AppStatus.Running;
            var events = UnityEngine.EventSystems.EventSystem.current;
            m_visiting = true;
            try
            {
                if (events) events.enabled = false;
                manager.CloseAllPopups();
                if (m_currentDistrict != building.DistrictOwner)
                {
                    await NavigateTo(building.DistrictOwner, Cancelled);
                    if (Cancelled() || m_currentDistrict != building.DistrictOwner) return;
                    while (!Cancelled() && manager.IsShowing(PopupType.Curtains))
                        await Awaitable.NextFrameAsync();
                }

                if (Cancelled() || m_contentScene.GetComponent<IWorldPlotController>() is not { } world)
                    return;
                if (!await world.FocusBuilding(building.Id, Cancelled) || Cancelled()) return;

                // A work order can be an empty lot, or finish while the camera moves.
                if (focusOnly)
                    return;
                if (m_applicationData.IsPlotReserved(building.Id))
                {
                    manager.ShowPopup(new ShowBuildingListContext(PopupType.WorkQueue, m_applicationData,
                        target => _ = VisitBuilding(target, true)));
                    return;
                }

                if (!m_applicationData.UserPlaceHolderData.TryGetValue(building.Id, out var plot)) return;
                if (plot.Status != PlaceHolderStatus.Occupied)
                {
                    manager.SelectPlaceHolder(new SelectPlaceHolderEventArgs(plot.Id, plot.Status), m_applicationData);
                    if (create.HasValue && manager.ActivePopup is Popup.Create.CreateBuildingPopup picker)
                        picker.HighlightBuilding(create.Value);
                    return;
                }
                bool shown = false;
                manager.ShowPopup(new ShowBuildingContext(PopupType.SelectBuilding, building), () => shown = true);
                while (!shown && !Cancelled() && manager.IsShowing(PopupType.SelectBuilding))
                    await Awaitable.NextFrameAsync();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                m_visiting = false;
                if (events) events.enabled = true;
            }
        }

        private void OpenCityInfoEventHandler(OpenCityInfoEventArgs args)
        {
            if (m_navigating || m_applicationData.AppStatus == AppStatus.Pause)
                return;

            m_gameUIController.PopupManager.ShowPopup(new ShowCityInfoContext(m_applicationData, district =>
            {
                if (m_currentDistrict == district)
                    m_gameUIController.PopupManager.CloseAllPopups();
                else
                    _ = NavigateFromUI(district);
            }));
        }

        private void OpenDistrictInfoEventHandler(OpenDistrictInfoEventArgs args)
        {
            if (m_navigating || m_currentDistrict.HasValue ||
                !m_applicationData.TryGetDistrict(args.DistrictName, out var district))
                return;

            var canEnter = m_applicationData.CanEnterDistrict(args.DistrictName);
            var label = canEnter ? Loc.Get(K.Districts.Enter) : args.DistrictName == DistrictName.Ironworks
                ? Loc.Get(K.Districts.Required, Data.Utility.DataUtility.IronworksHeadquartersLevel)
                : Loc.Get(K.Districts.Unavailable);
            Action enter = canEnter ? () => _ = NavigateFromUI(args.DistrictName) : null;
            var counts = new int[4];
            foreach (var plot in m_applicationData.UserPlaceHolderData.Values)
            {
                if (plot.DistrictOwner == args.DistrictName)
                    counts[(int)plot.Status]++;
            }

            m_gameUIController.PopupManager.ShowPopup(new ShowDistrictInfoContext(district, label, enter, counts));
        }

        private void BuildingProcessHandler(BuildingProcessEventArgs args)
        {
            m_applicationData.BuildingProcess(args);
        }

        private void SelectPlaceHolderHandler(SelectPlaceHolderEventArgs args)
        {
            if (m_applicationData.IsPlotReserved(args.PlaceHolderId))
                OpenWorkQueue();
            else
                m_gameUIController.PopupManager.SelectPlaceHolder(args, m_applicationData);
        }

        private void UnlockPlaceholderHandler(UnlockPlaceholderEventArgs args)
        {
            if (!m_applicationData.UserPlaceHolderData.TryGetValue(args.PlaceHolderId, out var before))
                return;

            m_applicationData.UnlockPlaceHolder(args);
            if (!before.HasRubble && before.Status != PlaceHolderStatus.Unlocked &&
                m_applicationData.UserPlaceHolderData[args.PlaceHolderId].Status == PlaceHolderStatus.Unlocked)
                SoundSystem.Instance.PlaySoundEffect(SoundType.Unlock);
        }


        private void ResetProgressEventHandler(ResetProgressEventArgs args)
        {
            m_gameUIController.PopupManager.ShowResetCurtain(2, (curtState) =>
            {
                if (curtState == CurtainsState.Showing)
                {
                    m_applicationData.ResetProgress();
                }
                else if (curtState == CurtainsState.Close && m_currentDistrict == DistrictName.Ironworks)
                {
                    _ = NavigateFromUI(null);
                }
            });
        }

        private void OpenResourcesInfoEventHandler(OpenResourcesInfoEventArgs args)
        {
            var context = m_applicationData.GetResourceInfoContext(args.ResourceType);
            m_gameUIController.PopupManager.ShowPopup(new ShowResourceInfoContext(PopupType.ResourceInfo, context));
        }

        private void OnAppStatusChangedHandler(AppStatus status)
        {
            if (m_gameUIController == null)
                return;

            if (status == AppStatus.Pause)
            {
                m_resumePending = false;
                m_interruptedVisit = m_visiting;
                m_pauseVersion++;
                m_gameUIController.Pause();
                m_gameUIController.PopupManager.ShowCurtains();
            }
            else if (status == AppStatus.Resuming)
            {
                if (m_navigating)
                {
                    m_resumePending = true;
                    return;
                }

                InitControllers();
                FinishResume();
            }
        }

        private void FinishResume()
        {
            m_resumePending = false;
            if (m_interruptedVisit)
            {
                m_interruptedVisit = false;
                m_gameUIController.PopupManager.CloseAllPopups();
                return;
            }

            RevealCity();
        }

        private void RevealCity()
        {
            m_gameUIController.PopupManager.RevealCity(3, m_applicationData.GetOfflineReward());
        }

        public async Task ShowUI(Scene scene)
        {
            if (m_gameUIController != null)
                return;

            var controller = scene.GetComponent<IGameUIController>();
            if (controller == null || !controller.PopupManager)
                throw new InvalidOperationException("The UI scene requires a game controller and popup manager.");

            m_gameUIController = controller;
            controller.Node.SetDispatcher(this);
            controller.HideUserInfo();
            controller.PopupManager.ShowCurtains();

            // During the initial map load only ApplicationData handles lifecycle events.
            // Reconcile once with the latest state instead of replaying stale transitions.
            try
            {
                await NavigateTo(null);
            }
            catch
            {
                controller.PopupManager.CloseAllPopups();
                m_gameUIController = null;
                throw;
            }

            m_applicationData.OnUserResourcesChanged += OnUserResourcesChangedHandler;
            m_applicationData.OnPlaceHolderStatusChanged += OnPlaceHolderStatusChangedHandler;
            m_applicationData.OnProgressReset += InitControllers;
            m_applicationData.OnQueueOrderChanged += job => SoundSystem.Instance.PlaySoundEffect(
                job.State == ConstructionJobState.Queued ? SoundType.WorkQueued : SoundType.WorkCancelled);
            m_applicationData.OnConstructionStarted += PlayWorkCue;
            m_applicationData.OnConstructionCompleted += PlayWorkCue;
            m_applicationData.OnBuildingDeleted += _ => SoundSystem.Instance.PlaySoundEffect(SoundType.Dismantle);
            m_applicationData.OnAppStatusChanged += OnAppStatusChangedHandler;
            if (m_applicationData.AppStatus == AppStatus.Running)
                RevealCity();
        }

        private void PlayWorkCue(ConstructionJob job)
        {
            if (m_navigating || job.DistrictOwner != m_currentDistrict)
                return;

            bool done = job.State == ConstructionJobState.Completed;
            SoundSystem.Instance.PlayWorkCue(job.Kind switch
            {
                ConstructionJobKind.Build => done ? SoundType.Complete : SoundType.Build,
                ConstructionJobKind.Upgrade => done ? SoundType.UpgradeComplete : SoundType.Upgrade,
                _ => done ? SoundType.ClearRubbleComplete : SoundType.ClearRubble
            }, sustained: job.DurationMs > BuildingEffects.ShortWorkSeconds * 1000);
        }

        private async Task NavigateFromUI(DistrictName? district)
        {
            try
            {
                await NavigateTo(district);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private async Task NavigateTo(DistrictName? district, Func<bool> cancelled = null)
        {
            if (m_navigating || (m_contentScene.isLoaded && (m_currentDistrict == district ||
                m_applicationData.AppStatus == AppStatus.Pause)))
                return;

            if (district.HasValue && !m_applicationData.CanEnterDistrict(district.Value))
                return;

            var destination = district switch
            {
                DistrictName.CityCore => SceneName.CityCore,
                DistrictName.Ironworks => SceneName.Ironworks,
                _ => SceneName.Map
            };

            m_navigating = true;
            var useCurtains = m_contentScene.isLoaded;
            try
            {
                if (useCurtains)
                {
                    m_gameUIController.Pause();
                    if (!await m_gameUIController.PopupManager.ShowNavigationCurtain(district))
                        return;
                }

                var next = await m_sceneLoader.ReplaceScene(m_contentScene, destination, scene =>
                    district.HasValue ? m_environment.HasDistrictController(scene) :
                    scene.GetComponent<IMapController>() != null, cancelled);

                if (!next.isLoaded)
                {
                    throw new InvalidOperationException($"Scene {destination} is not loaded.");
                }

                m_contentScene = next;
                m_currentDistrict = district;
                SoundSystem.Instance.PlayAmbientSound(destination switch
                {
                    SceneName.CityCore => SoundType.CityCoreAmbient,
                    SceneName.Ironworks => SoundType.IronworksAmbient,
                    _ => SoundType.MapAmbient
                });
                if (useCurtains)
                    SoundSystem.Instance.PlaySoundEffect(SoundType.Travel);
                if (district.HasValue)
                {
                    m_gameUIController.SetMapMode(null);
                    if (next.GetComponent<IWorldPlotController>() is { } world)
                        world.InputBlocked = () => m_visiting || m_navigating || m_gameUIController.PopupManager.IsPopupOpen ||
                            m_applicationData.AppStatus != AppStatus.Running;
                    m_environment.BindDistrict(next, district.Value);
                    m_gameUIController.ShowUserInfo();
                }
                else
                {
                    m_environment.ClearDistrict();
                    var map = next.GetComponent<IMapController>();
                    m_gameUIController.SetMapMode(map.TopDivider);
                    map.Show(this, m_applicationData.CanEnterDistrict);
                    m_gameUIController.HideUserInfo();
                }
            }
            catch (OperationCanceledException) when (cancelled != null)
            {
                // A building visit was interrupted. The loader has already finished cleanup.
            }
            finally
            {
                FinishNavigation(useCurtains);
            }
        }

        private void FinishNavigation(bool useCurtains)
        {
            m_navigating = false;
            if (useCurtains)
            {
                m_gameUIController.PopupManager.FinishNavigationCurtain();
            }

            if (m_contentScene.isLoaded && m_applicationData.AppStatus != AppStatus.Pause)
            {
                InitControllers();
                if (m_resumePending)
                {
                    FinishResume();
                }
            }
        }
    }
}
