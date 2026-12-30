using System;
using System.Collections.Generic;
using System.Linq;
using Common.Lifecycle;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.ContentLibrary.Templates.Placeholder;
using Data.Enum;
using Data.Events;
using Data.Factory;
using Data.Interface;
using Data.Loader;
using Data.Model;
using Data.Model.Popup;
using Data.Narrative;
using Data.Persistent;
using Data.Processor;
using Data.Restoration;
using Data.Utility;
using UnityEngine;

namespace Data
{
    internal class ApplicationData : IApplicationData, ILifecycleDelegate, IDialogueFeed, IDialogueJournal
    {
        internal const int CheckpointIntervalSeconds = 30;
        internal const int RetryIntervalSeconds = 5;

        public ApplicationData() : this(new UserDataLoader(), new Processor.Processor(),
            () => DateTimeOffset.UtcNow.ToUnixTimeSeconds(), () => Time.realtimeSinceStartupAsDouble,
            utcMilliseconds: () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
        {
#if UNITY_EDITOR
            m_allowPreview = true;
#endif
            LifecycleManager.Instance.AddDelegate(this);
            LifecycleManager.Instance.OnFrame += UpdateConstruction;
        }

        internal ApplicationData(UserDataLoader loader, IProcessor ticks, Func<long> utcSeconds,
            Func<double> realtime, IAssetLibrary assets = null, IPlaceholderMapTemplate placeholders = null,
            Func<long> utcMilliseconds = null, ConstructionBalanceTemplate balance = null,
            DialogueCatalog dialogue = null, RestorationCatalog restoration = null)
        {
            m_userDataLoader = loader;
            m_ticks = ticks;
            m_ticks.OnProcess += OnProductionTick;
            m_utcMilliseconds = utcMilliseconds ?? (() => utcSeconds() * 1000L);
            m_realtime = realtime;
            m_assetLibrary = assets;
            m_placeholderMapTemplate = placeholders;
            m_balance = balance;
            m_dialogue = dialogue;
            m_restorationCatalog = restoration;
        }

        private readonly IProcessor m_ticks;
        private readonly Func<long> m_utcMilliseconds;
        public long UtcMilliseconds => Math.Max(TimeWatermarkMs, m_utcMilliseconds());
        private readonly Func<double> m_realtime;
        private IAssetLibrary m_assetLibrary;
        private IPlaceholderMapTemplate m_placeholderMapTemplate;
        private UserData m_userData;
        private ConstructionBalanceTemplate m_balance;
        private ConstructionScheduler m_scheduler;
        private readonly DialogueCatalog m_dialogue;
        private DialogueSelector m_selector;
#if UNITY_EDITOR
        private readonly bool m_allowPreview;
        private bool m_preview;
#endif
        internal IReadOnlyList<DialogueDecision> PendingDialogue => m_userData.Dialogue.Pending;
        public IReadOnlyList<ConstructionJob> ActiveJobs => m_scheduler.ActiveJobs;
        public IReadOnlyList<ConstructionJob> QueuedJobs => m_scheduler.QueuedJobs;
        internal IReadOnlyList<NarrativeEvent> NarrativeEvents => m_userData.Narrative.Entries;
        public int CrewCount => m_scheduler.CrewCount;
        public int QueueCapacity => m_scheduler.QueueCapacity;
        public (int Crews, int QueueSlots) WorkUnlocks => m_scheduler.WorkUnlocks;
        public bool IsPlotReserved(string plotId) => m_scheduler.IsReserved(plotId);
        public event Action OnConstructionChanged;
        public event Action<ConstructionJob> OnQueueOrderChanged;
        public event Action<ConstructionJob> OnConstructionStarted;
        public event Action<ConstructionJob> OnConstructionCompleted;

        private IBuildingFactory m_buildingFactory;
        private readonly UserDataProcessor m_userDataProcessor = new();
        private readonly UserDataLoader m_userDataLoader;
        private long TimeWatermarkMs => m_userData?.TimeWatermarkMs ?? 0;
        private RestorationCatalog m_restorationCatalog;
        private RestorationQuote m_openQuote;

        public bool HeadquartersRestored => m_userData?.Restoration?.HasUnlock(UnlockKind.RestoredHeadquarters) == true;
        public bool RestorationArchiveUnlocked => m_userData?.Restoration?.HasUnlock(UnlockKind.Archive) == true;

        // Include every contribution at its original price, even after a catalog revision.
        public IReadOnlyList<(GameResourceType Resource, long Amount)> GetRestorationDeliveries() =>
            m_userData.Restoration.Receipts.SelectMany(receipt => receipt.Amounts)
                .GroupBy(line => line.Resource).OrderBy(group => group.Key)
                .Select(group => (group.Key, group.Sum(line => (long)line.Amount))).ToArray();

        public RestorationStatus Restoration { get; private set; }
        private double m_nextCheckpoint;
        private bool m_applicationPaused;
        private bool m_applicationUnfocused;
        private OfflineReward m_offlineReward;
        private AppStatus m_currentStatus;
        private DistrictName m_currentDistrict;
        public IList<BuildingModel> UserBuildings => m_userData.UserBuildingsData.BuildingsMap.Values.ToList();
        public UserResources UserResources => m_userData.UserResources;
        public UserBuildingsData UserBuildingsData => m_userData.UserBuildingsData;

        public IReadOnlyDictionary<string, PlaceholderModel> UserPlaceHolderData =>
            m_userData.UserPlaceHolderData.PlaceHolderDataMap;

        public event Action<BuildingModel> OnBuildingCreated;
        public event Action<BuildingModel> OnBuildingUpgradeStarted;
        public event Action<BuildingModel> OnBuildingDeleted;
        public event Action OnProgressReset;
        public event Action<PlaceholderModel> OnPlaceHolderStatusChanged;
        public event Action<AppStatus> OnAppStatusChanged;
        public event Action<UserResources> OnUserResourcesChanged;

        public void InitApplicationData(Action complete)
        {
            if (m_currentStatus != AppStatus.None)
                return;

            m_currentStatus = AppStatus.Initializing;
            OnAppStatusChanged?.Invoke(m_currentStatus);

            if (m_assetLibrary == null)
                m_assetLibrary = Resources.Load<AssetLibrary>("AssetLibrary");

            if (m_placeholderMapTemplate == null)
                m_placeholderMapTemplate = Resources.Load<PlaceholderMapTemplate>("PlaceholderMap");

            if (m_balance == null)
                m_balance = Resources.Load<ConstructionBalanceTemplate>("ConstructionBalance");

            var catalog = m_dialogue ? m_dialogue : DialogueCatalog.Load();
#if UNITY_EDITOR
            if (m_allowPreview && catalog && catalog.Lines.Any(line => line.Status == Approval.InReview) &&
                !catalog.Lines.Any(line => line.Status is Approval.Approved or Approval.Published))
                catalog = DialoguePreview.Catalog;
            m_preview = DialoguePreview.IsPreview(catalog);
#endif
            m_selector = DialogueSelector.Create(catalog, RestorationStory.Load());
            if (!m_restorationCatalog)
                m_restorationCatalog = RestorationCatalog.Load();
            LoadSaveData();

            if (m_userData == null)
            {
                InitializeProgress(UserData.CreateFresh(m_assetLibrary));
            }

            m_buildingFactory = new BuildingFactory(m_assetLibrary, () => UtcMilliseconds);

            m_currentStatus = AppStatus.Init;
            OnAppStatusChanged?.Invoke(m_currentStatus);

            // Loading or creating progress has already checkpointed the initial state.
            // Let UI loading proceed while suspended, without starting a production tick.
            if (ShouldSuspend)
            {
                m_currentStatus = AppStatus.Pause;
                OnAppStatusChanged?.Invoke(m_currentStatus);
            }
            else
            {
                StartRunning();
            }
            complete?.Invoke();
        }

        private void LoadSaveData()
        {
            var save = m_userDataLoader.Load(m_assetLibrary);

            if (save != null)
            {
                m_userData = new UserData(m_assetLibrary, save, m_balance);

                BindCity();
                ApplyOfflineProgress();
            }
        }

        private void InitializeProgress(UserData userData)
        {
            m_userData = userData;
            Restoration = null;
            m_openQuote = null;
            m_offlineReward = null;
            BindCity();

            SaveUserData();
        }

        private void BindCity()
        {
#if UNITY_EDITOR
            if (m_preview)
                m_userData.UsePreview();
#endif
            m_userDataProcessor.Init(m_assetLibrary, m_userData);
            m_scheduler = new ConstructionScheduler(m_userData, m_assetLibrary, m_placeholderMapTemplate, m_balance);
        }

        private void PublishWorkChanges(bool changed)
        {
            while (m_scheduler.TryDequeueChange(out var job))
            {
                changed = true;
                if (job.State is ConstructionJobState.Queued or ConstructionJobState.Cancelled)
                {
                    OnQueueOrderChanged?.Invoke(job);
                    continue;
                }

                if (job.State == ConstructionJobState.Completed)
                {
                    OnConstructionCompleted?.Invoke(job);
                    continue;
                }

                var building = UserBuildingsData.BuildingsMap[job.PlotId];
                if (job.Kind == ConstructionJobKind.Build)
                    OnBuildingCreated?.Invoke(building);
                else if (job.Kind == ConstructionJobKind.Upgrade)
                    OnBuildingUpgradeStarted?.Invoke(building);
                OnConstructionStarted?.Invoke(job);
            }
            if (changed)
                OnConstructionChanged?.Invoke();
        }

        private void UpdateConstruction()
        {
            if (m_currentStatus != AppStatus.Running)
                return;

            if (m_scheduler.Advance(UtcMilliseconds, retryWaiting: false))
                CommitWork();
        }

        private void ProcessPendingWork()
        {
            if (m_scheduler.Advance(UtcMilliseconds, retryWaiting: true))
                CommitWork();
        }

        private void CommitWork()
        {
            SaveUserData();
            UserResources.InvokeUpdateResources();
        }

        private void OnProductionTick()
        {
            if (m_currentStatus != AppStatus.Running)
                return;

            m_userDataProcessor.Advance(1);
            if (m_scheduler.Advance(UtcMilliseconds, retryWaiting: true))
            {
                CommitWork();
                return;
            }
            if (m_realtime() >= m_nextCheckpoint)
                SaveUserData();
            UserResources.InvokeUpdateResources();
        }

        private void OnResourcesChangedHandler(UserResources data) => OnUserResourcesChanged?.Invoke(data);

        private void OnPlaceHolderStatusChangedHandler(PlaceholderModel model)
        {
            OnPlaceHolderStatusChanged?.Invoke(model);
        }

        public void SetCurrentDistrict(DistrictName currentDistrict)
        {
            m_currentDistrict = currentDistrict;
            if (currentDistrict != DistrictName.CityCore || m_userData == null)
                return;

            // Scene binding can finish while paused. Preserve the full offline interval.
            long nowMs = ShouldSuspend ? TimeWatermarkMs : UtcMilliseconds;
            if (m_userData.TryIntroduceHeadquarters(nowMs))
                SaveUserData(nowMs);
        }

        public bool TryGetDistrict(DistrictName district, out SceneTemplate template) =>
            m_assetLibrary.TryGetDistrict(district, out template);

        public bool CanEnterDistrict(DistrictName district)
        {
            if (district == DistrictName.CityCore)
                return true;

            return district == DistrictName.Ironworks &&
                UserBuildingsData.TryGetBuildingsByType(BuildingType.MainBuilding, out var headquarters) &&
                headquarters.Any(building => building.DistrictOwner == DistrictName.CityCore && building.Level >= 3);
        }

        public IList<IBuildingTemplate> GetAvailableBuilding()
        {
            var templates = new List<IBuildingTemplate>();
            foreach (var template in m_assetLibrary.Buildings)
            {
                var context = template.BuildingContext;
                if (context.BuildingType is BuildingType.DestroyedBuilding or BuildingType.MainBuilding)
                    continue;

                UserBuildingsData.TryGetBuildingsByType(context.BuildingType, out var buildings);
                int count = (buildings?.Count ?? 0) + m_scheduler.PendingCopies(template.Id);
                if (count == 0 || (context.DuplicateModel is { CanDuplicate: true } duplicates &&
                                   count < duplicates.MaxDuplicateAmount))
                    templates.Add(template);
            }
            return templates;
        }

        public void BuildingProcess(BuildingProcessEventArgs args)
        {
            if (m_currentStatus != AppStatus.Running || string.IsNullOrEmpty(args?.BuildingId))
                return;

            ProcessPendingWork();
            if (args.BuildingActionType == BuildingActionType.DismantleBuildingRequest)
            {
                if (!IsPlotReserved(args.BuildingId) &&
                    m_buildingFactory.TryDismantleBuilding(m_assetLibrary, m_userData, args, out var removed))
                {
                    SaveUserData();
                    OnBuildingDeleted?.Invoke(removed);
                }
                return;
            }

            if (m_scheduler.TrySubmit(m_currentDistrict, args, UtcMilliseconds))
                CommitWork();
        }

        public bool TryCancelQueuedJob(string jobId)
        {
            if (m_currentStatus != AppStatus.Running || !m_scheduler.TryCancel(jobId))
                return false;

            CommitWork();
            return true;
        }

        public UpgradeBuildingContext GetUpgradeBuildingContext(BuildingModel buildingModel)
        {
            bool hasDuration = m_balance.TryGetUpgradeSeconds(buildingModel.Template.BuildingContext.BuildingType,
                buildingModel.Level + 1, out int seconds);
            return DataUtility.GetUpgradeBuildingContext(buildingModel, m_assetLibrary, m_userData,
                hasDuration && m_scheduler.HasSpace && !IsPlotReserved(buildingModel.Id), seconds);
        }

        public bool CanBuildAny()
        {
            if (!m_scheduler.HasSpace)
                return false;

            foreach (var template in m_assetLibrary.Buildings)
            {
                if (!DataUtility.CanCreateBuilding(UserBuildingsData, template, m_scheduler.PendingCopies(template.Id)))
                    continue;

                var costs = DataUtility.GetCreateCosts(UserBuildingsData, template, m_scheduler.PendingCopies(template.Id));
                if (costs != null && costs.All(item => UserResources.GetGameResourceValue(item.Type) >= item.Cost))
                    return true;
            }
            return false;
        }

        public bool CanUpgradeBuilding(string id) =>
            m_scheduler.HasSpace && !IsPlotReserved(id) &&
            UserBuildingsData.TryGetBuildingModel(id, out var building) &&
            DataUtility.CanUpgrade(building, m_userData, out _);

        public PlaceHolderRequirementsModel GetPlaceHolderRequirements(string id)
        {
            bool available = !IsPlotReserved(id) && (m_scheduler.HasSpace ||
                (id != null && UserPlaceHolderData.TryGetValue(id, out var plot) && !plot.HasRubble));
            return DataUtility.GetPlaceHolderRequirements(id, m_assetLibrary, m_placeholderMapTemplate,
                m_userData, m_currentDistrict, available);
        }

        public void UnlockPlaceHolder(UnlockPlaceholderEventArgs args)
        {
            if (m_currentStatus != AppStatus.Running || string.IsNullOrEmpty(args.PlaceHolderId) ||
                !UserPlaceHolderData.TryGetValue(args.PlaceHolderId, out var plot) ||
                plot.DistrictOwner != m_currentDistrict)
                return;

            ProcessPendingWork();
            if (plot.HasRubble)
            {
                if (m_scheduler.TryClear(plot, UtcMilliseconds))
                    CommitWork();
            }
            else if (DataUtility.TryUnlockPlaceHolder(plot.Id, m_placeholderMapTemplate, m_userData, m_currentDistrict))
            {
                SaveUserData();
            }
        }

        public IReadOnlyList<ResourceRewardModel> GetDismantleLoss(BuildingModel building)
        {
            var losses = new List<ResourceRewardModel>();
            foreach (var (type, amount, _) in DataUtility.GetDismantleResourceLoss(m_assetLibrary,
                         m_userData.UserBuildingsData, m_userData.UserResources, building))
            {
                if (m_assetLibrary.TryGetGameResource(type, out var resource))
                    losses.Add(new ResourceRewardModel(resource.Icon, resource.GameResourceType, amount));
            }
            return losses;
        }

        public SelectBuildingInfo GetBuildingInfo(string id)
        {
            return BuildingInfoBuilder.GetBuildingInfo(id, m_assetLibrary, m_userData.UserBuildingsData,
                GetBuildingCondition(id));
        }

        public ConditionModel GetBuildingCondition(string id) =>
            m_userData.UserBuildingsData.TryGetBuildingModel(id, out var building)
                ? m_userDataProcessor.GetBuildingCondition(building) : null;

        public CreateBuildingRequirementsContext GetCreateBuildingContext(IBuildingTemplate template)
        {
            bool hasDuration = m_balance.TryGetBuildSeconds(template.BuildingContext.BuildingType, out int seconds);
            return DataUtility.GetCreateBuildingRequirementContext(m_userData.UserResources,
                m_userData.UserBuildingsData, template, m_assetLibrary, hasDuration && m_scheduler.HasSpace,
                m_scheduler.PendingCopies(template.Id), seconds);
        }

        public OfflineReward GetOfflineReward()
        {
            return m_offlineReward;
        }

        public TutorialSave Tutorial => m_userData.Tutorial;

        public void SaveTutorial(TutorialSave tutorial)
        {
            m_userData.Tutorial = tutorial;
            SaveUserData();
        }

        public void ResetProgress()
        {
            var resetCity = UserData.CreateFresh(m_assetLibrary);
            m_ticks.StopProcess();

            m_userData.UserResources.OnUserResourcesChanged -= OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged -= OnPlaceHolderStatusChangedHandler;

            InitializeProgress(resetCity);

            m_userData.UserResources.OnUserResourcesChanged += OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged += OnPlaceHolderStatusChangedHandler;

            m_ticks.StartProcess(1);
            OnProgressReset?.Invoke();
        }

        public AppStatus AppStatus => m_currentStatus;

        public IReadOnlyList<ResourceBalance> GetResourceBalance() => m_userDataProcessor.GetResourceBalance();
        public IReadOnlyDictionary<string, BuildingStatus> GetBuildingStatuses() => m_userDataProcessor.GetBuildingStatuses();

        public ResourceInfoContext GetResourceInfoContext(GameResourceType resourceType)
        {
            m_assetLibrary.TryGetGameResource(resourceType, out var gameResource);
            m_assetLibrary.TryGetBuildingTemplateByResourceType(resourceType, out var buildingTemplate);
            var (currentProduction, currentUse) = m_userDataProcessor.GetResourceRates(resourceType);
            float capacity = DataUtility.GetResourceMaxCapacity(gameResource, UserBuildingsData);

            ResourceInfoContext context = new ResourceInfoContext(resourceType, gameResource.Icon,
                gameResource.Description, buildingTemplate.BuildingContext.BuildingType, buildingTemplate.IconSmall,
                currentProduction, UserResources.GetGameResourceValue(resourceType), capacity, currentUse);

            return context;
        }

        private void ApplyOfflineProgress()
        {
            // Persist exactly the interval that was simulated, even across a clock rollback.
            long nowMs = UtcMilliseconds;
            m_offlineReward = m_userDataProcessor.SimulateOffline(TimeWatermarkMs, nowMs, m_scheduler);
            int before = m_userData.Restoration?.Completed.Count ?? 0;
            if (SaveUserData(nowMs) && m_restorationCatalog)
            {
                foreach (var completion in m_userData.Restoration.Completed.Skip(before))
                {
                    var goal = Array.Find(m_restorationCatalog.Objectives, o => o?.Id == completion.ObjectiveId);
                    if (goal != null) m_offlineReward.AddObjective(goal.Id);
                }
            }
        }

        internal void AdvanceStory(RevealStage stage, params string[] flags)
        {
            if (m_userData.Dialogue.AdvanceStory(m_selector, stage, flags))
                SaveUserData(ShouldSuspend ? TimeWatermarkMs : UtcMilliseconds);
        }

        IReadOnlyList<JournalEntry> IDialogueJournal.Entries => m_userData.Dialogue.Entries;
        int IDialogueJournal.UnreadCount => m_userData.Dialogue.UnreadCount;

        void IDialogueJournal.Read(string lineId)
        {
            if (m_userData.Dialogue.Read(lineId))
                SaveUserData(ShouldSuspend ? TimeWatermarkMs : UtcMilliseconds);
        }

        bool IDialogueFeed.IsCurrent(string lineId) => m_userData.Dialogue.IsCurrent(lineId);

        void IDialogueFeed.Interrupt(string lineId) => m_userData.Dialogue.Interrupt(lineId);

        void IDialogueFeed.Finish(string lineId)
        {
            if (m_userData.Dialogue.IsCurrent(lineId) && m_userData.Dialogue.Presented(lineId))
                ((IDialogueJournal)this).Read(lineId);
        }

        DialogueCard IDialogueFeed.Peek(DistrictName district)
        {
            if (m_selector == null)
                return null;

            DialogueCard next = null;
            for (int i = 0; i < PendingDialogue.Count; i++)
            {
                var decision = PendingDialogue[i];
                var entry = m_userData.Narrative.Find(decision.EventId);
                if (entry != null && entry.District != district)
                    continue;

                bool priority = entry == null || entry.Kind == NarrativeEventKind.HeadquartersIntroduced;
                if (!priority && next != null)
                    continue;
                var site = RestorationStory.Site(decision.LineId, m_restorationCatalog, district);
                var card = m_selector.Card(decision, entry, site);
                if (card == null)
                    continue;
                if (priority)
                    return card;
                next = card;
            }
            return next;
        }

        bool IDialogueFeed.Begin(string lineId)
        {
            var progress = m_userData.Dialogue;
            if (!progress.BeginPresentation(lineId))
                return false;
            if (SaveUserData(UtcMilliseconds))
                return true;

            progress.CancelFailedWrite(lineId);
            return false;
        }

        void IDialogueFeed.Confirm(string lineId, DistrictName? archiveOverflow)
        {
            if (!m_userData.Dialogue.ConfirmPresentation(m_selector, lineId))
                return;

            if (archiveOverflow.HasValue)
                ArchivePending(archiveOverflow.Value);
            SaveUserData(ShouldSuspend ? TimeWatermarkMs : UtcMilliseconds);
        }

        void IDialogueFeed.ArchiveRemaining(DistrictName district)
        {
            if (ArchivePending(district))
                SaveUserData(UtcMilliseconds);
        }

        private bool ArchivePending(DistrictName district)
        {
            bool changed = false;
            foreach (var decision in PendingDialogue)
            {
                var entry = m_userData.Narrative.Find(decision.EventId);
                if (entry == null || entry.District == district)
                    changed |= m_userData.Dialogue.Archive(decision.LineId);
            }
            return changed;
        }

        public RestorationPreview GetRestorationPreview()
        {
            if (Restoration == null || !m_restorationCatalog || m_userData.Restoration == null)
                return null;
            var goal = m_restorationCatalog.Current(m_userData.Restoration);
            if (goal == null || goal.Id != Restoration.ObjectiveId)
                return null;

            long now = UtcMilliseconds;
            var city = m_userData.CaptureCity(now / 1000, (int)(now % 1000));
            return new RestorationPreview(m_restorationCatalog, goal,
                RestorationStatus.Evaluate(goal, city, m_assetLibrary, CanEnterDistrict));
        }

        // Cross-district inspection never changes the selected district or authorizes a purchase.
        public (PlaceHolderRequirementsModel Requirements, int Seconds) PreviewClearance(string plotId)
        {
            if (string.IsNullOrEmpty(plotId) || !UserPlaceHolderData.TryGetValue(plotId, out var plot) ||
                !plot.HasRubble || !m_balance.TryGetClearSeconds(plot, out int seconds))
                return default;
            return (DataUtility.GetPlaceHolderRequirements(plotId, m_assetLibrary, m_placeholderMapTemplate,
                m_userData, plot.DistrictOwner, m_scheduler.HasSpace && !IsPlotReserved(plotId)), seconds);
        }

        public RestorationQuote GetRestorationQuote()
        {
            m_openQuote = null;
            if (m_currentStatus != AppStatus.Running || ShouldSuspend || !m_restorationCatalog)
                return null;
            var goal = m_restorationCatalog.Current(m_userData.Restoration);
            if (goal == null || goal.Delivery.Length == 0)
                return null;

            long now = UtcMilliseconds;
            var snapshot = m_userData.CaptureCity(now / 1000, (int)(now % 1000));
            var live = RestorationStatus.Evaluate(goal, snapshot, m_assetLibrary, CanEnterDistrict);
            return m_openQuote = new RestorationQuote(goal, live, m_restorationCatalog.ContentVersion);
        }

        public DeliveryResult ConfirmRestorationDelivery(RestorationQuote quote)
        {
            if (m_currentStatus != AppStatus.Running || ShouldSuspend)
                return DeliveryResult.NotRunning;
            if (quote == null || quote != m_openQuote || !m_restorationCatalog)
                return DeliveryResult.StaleQuote;

            // Settle due jobs at their normal price before checking balances for this delivery.
            ProcessPendingWork();
            var current = m_restorationCatalog.Current(m_userData.Restoration);
            if (current == null || current.Id != quote.ObjectiveId || quote != m_openQuote || ShouldSuspend)
                return DeliveryResult.StaleQuote;

            long now = UtcMilliseconds;
            var checkpoint = m_userData.CaptureCity(now / 1000, (int)(now % 1000));
            var live = RestorationStatus.Evaluate(current, checkpoint, m_assetLibrary, CanEnterDistrict);
            var result = quote.Stage(checkpoint, current, live, m_restorationCatalog.ContentVersion);
            if (result is not (DeliveryResult.Completed or DeliveryResult.Contributed))
                return result;

            if (result == DeliveryResult.Completed)
                current = m_restorationCatalog.Complete(checkpoint.Restoration, current, now);
            m_userData.AttachHistory(checkpoint, m_selector);
            if (!CommitCheckpoint(checkpoint, current, true))
                return DeliveryResult.SaveFailed;

            // A new crew or a lower price can make a waiting order eligible at this instant.
            if (result == DeliveryResult.Completed && QueuedJobs.Count > 0 && m_scheduler.Advance(now, retryWaiting: true))
                CommitWork();
            else
                UserResources.InvokeUpdateResources();
            return result;
        }

        private void SaveUserData() => SaveUserData(UtcMilliseconds);

        private bool SaveUserData(long timeMs)
        {
            var checkpoint = m_userData.ToSave(timeMs / 1000, (int)(timeMs % 1000), m_selector);
            var current = m_restorationCatalog ? m_restorationCatalog.Current(checkpoint.Restoration) : null;
            return CommitCheckpoint(checkpoint, current, false);
        }

        private bool CommitCheckpoint(SaveModel checkpoint, RestorationObjective current, bool paid)
        {
            long timeMs = checkpoint.Time * 1000L + checkpoint.Millisecond;
            // Free objectives also settle on offline return. Paid objectives always wait for confirmation.
            while (current != null && current.Delivery.Length == 0 &&
                   RestorationStatus.Evaluate(current, checkpoint, m_assetLibrary, CanEnterDistrict).RequirementsMet)
            {
                current = m_restorationCatalog.Complete(checkpoint.Restoration, current, timeMs);
            }
            if (current != null)
                checkpoint.Restoration.CurrentObjectiveId = current.Id;

            m_userData.StageMilestones(checkpoint, m_selector);
            bool capacityChanged = false;
            bool saved = m_userDataLoader.Save(checkpoint);
            if (saved)
            {
                if (paid || current?.Id != m_userData.Restoration.CurrentObjectiveId)
                    m_openQuote = null;
                m_userData.AcceptRestoration(checkpoint, paid);
                capacityChanged = m_scheduler.RefreshUnlocks();
                Restoration = current == null ? null :
                    RestorationStatus.Evaluate(current, checkpoint, m_assetLibrary, CanEnterDistrict);
                m_userData.Narrative.MarkSaved();
                m_userData.Dialogue.MarkSaved();
            }
            // In-memory progress covers this instant even when the disk write needs a retry.
            m_userData.TimeWatermarkMs = timeMs;
            m_nextCheckpoint = m_realtime() + (saved ? CheckpointIntervalSeconds : RetryIntervalSeconds);
            PublishWorkChanges(capacityChanged);
            if (capacityChanged && !paid && m_currentStatus == AppStatus.Running)
                UserResources.InvokeUpdateResources();
            return saved;
        }

        public void OnApplicationQuit()
        {
            m_openQuote = null;
            if (m_userData == null)
                return;

            m_ticks.StopProcess();
            if (m_currentStatus != AppStatus.Pause)
                SaveUserData();
        }

        public void OnApplicationFocus(bool hasFocus)
        {
#if !UNITY_EDITOR
            SetFocus(hasFocus);
#endif
        }

        public void OnApplicationPause(bool pauseStatus)
        {
#if !UNITY_EDITOR
            SetPaused(pauseStatus);
#endif
        }

        internal void SetFocus(bool hasFocus)
        {
            m_applicationUnfocused = !hasFocus;
            ReconcileLifecycle();
        }

        internal void SetPaused(bool paused)
        {
            m_applicationPaused = paused;
            ReconcileLifecycle();
        }

        private bool ShouldSuspend => m_applicationPaused || m_applicationUnfocused;

        private void ReconcileLifecycle()
        {
            // Before Init completes, only remember the latest focus and pause flags.
            if (ShouldSuspend && m_currentStatus == AppStatus.Running)
                PauseGame();
            else if (!ShouldSuspend && m_currentStatus == AppStatus.Pause)
                ResumeGame();
        }

        private void PauseGame()
        {
            m_openQuote = null;
            m_userData.UserResources.OnUserResourcesChanged -= OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged -= OnPlaceHolderStatusChangedHandler;
            m_ticks.StopProcess();
            SaveUserData();
            m_currentStatus = AppStatus.Pause;
            OnAppStatusChanged?.Invoke(m_currentStatus);
        }

        private void ResumeGame()
        {
            ApplyOfflineProgress();
            m_currentStatus = AppStatus.Resuming;
            OnAppStatusChanged?.Invoke(m_currentStatus);
            StartRunning();
            ReconcileLifecycle();
        }

        private void StartRunning()
        {
            m_userData.UserResources.OnUserResourcesChanged += OnResourcesChangedHandler;
            m_userData.UserPlaceHolderData.OnPlaceHolderStatusChanged += OnPlaceHolderStatusChangedHandler;
            m_ticks.StartProcess(1);
            m_currentStatus = AppStatus.Running;
            OnAppStatusChanged?.Invoke(m_currentStatus);
        }
    }
}
