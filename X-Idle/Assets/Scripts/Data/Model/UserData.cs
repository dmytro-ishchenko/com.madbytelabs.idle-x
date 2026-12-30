using System;
using System.Collections.Generic;
using Data.ContentLibrary;
using Data.ContentLibrary.Templates;
using Data.Enum;
using Data.Narrative;
using Data.Persistent;
using Data.Restoration;

namespace Data.Model
{
    internal class UserData
    {
        internal static UserData CreateFresh(IAssetLibrary assets)
        {
            if (!assets.TryGetBuildingTemplateByType(BuildingType.DestroyedBuilding, out var emptyPlot))
                throw new InvalidOperationException("Missing empty plot template.");

            var buildings = new List<BuildingModel>();
            var plots = new UserPlaceHolderData();
            foreach (var district in assets.Districts)
            foreach (var plot in district.SceneBuildings)
            {
                if (!assets.TryGetBuildingTemplate(plot.BuildingTemplateId, out var template))
                    throw new InvalidOperationException($"Missing building template {plot.BuildingTemplateId}.");

                var status = plot.PlaceHolderStatus;
                bool isCityHeadquarters = district.DistrictName == DistrictName.CityCore &&
                    template.BuildingContext.BuildingType == BuildingType.MainBuilding;
                if (!isCityHeadquarters)
                {
                    template = emptyPlot;
                    if (status == PlaceHolderStatus.Occupied)
                        status = PlaceHolderStatus.Unlocked;
                }

                buildings.Add(new BuildingModel(plot.Id, district.DistrictName, template, 1));
                plots.AddPlaceHolder(plot.Id, new PlaceholderModel(plot.Id, district.DistrictName,
                    template.Id, status, plot.PlaceHolderType));
            }

            return new UserData(plots, buildings);
        }

        public UserData(UserPlaceHolderData placeHolderData, List<BuildingModel> buildings)
        {
            Narrative = new NarrativeEventLog();
            m_dialogue = new DialogueProgress();
            UserPlaceHolderData = placeHolderData;

            if (buildings is { Count: > 0 })
            {
                foreach (var building in buildings)
                {
                    UserBuildingsData.AddStartBuildingModel(building.Id, building);
                }
            }
        }

        public UserData(IAssetLibrary assetLibrary, SaveModel saveModel, ConstructionBalanceTemplate balance = null)
        {
            TimeWatermarkMs = saveModel.Time * 1000L + saveModel.Millisecond;
            Narrative = new NarrativeEventLog(saveModel.SchemaVersion >= 3 ? saveModel.NarrativeEvents : null);
            m_dialogue = new DialogueProgress(saveModel.SchemaVersion >= 4 ? saveModel.Dialogue : null);
#if UNITY_EDITOR
            if (saveModel.SchemaVersion >= 5 &&
                saveModel.PreviewDialogue?.IsValid(saveModel.NarrativeEvents, saveModel.SchemaVersion) == true)
                m_savedPreview = new DialogueProgress(saveModel.PreviewDialogue).Snapshot();
#endif
            if (saveModel.SchemaVersion >= SaveModel.RestorationSchemaVersion)
            {
                Restoration = saveModel.Restoration.Snapshot();
                UserBuildingsData.Economy = new RestorationEconomy(Restoration);
            }
            Tutorial = saveModel.Tutorial;
            foreach (var resource in saveModel.Resources)
            {
                UserResources.SetGameResource(resource.ResourceType, resource.Amount);
            }

            foreach (var building in saveModel.Buildings)
            {
                assetLibrary.TryGetBuildingTemplate(building.BuildingTemplateId, out var buildingTemplate);
                UserBuildingsData.AddStartBuildingModel(building.Id,
                    new BuildingModel(building.Id, building.DistrictOwner, buildingTemplate, building.Level,
                        building.Construction, building.CompletesAtUtcMs));
            }

            foreach (var placeholder in saveModel.PlaceHolders)
            {
                var placeholderType = placeholder.PlaceHolderType;
                if (assetLibrary.TryGetDistrict(placeholder.DistrictOwner, out var district))
                {
                    var configured = district.SceneBuildings.Find(plot => plot.Id == placeholder.Id);
                    if (configured != null && placeholder.PlaceHolderStatus is PlaceHolderStatus.Locked or PlaceHolderStatus.Blocked)
                        placeholderType = configured.PlaceHolderType;
                }
                UserPlaceHolderData.AddPlaceHolder(placeholder.Id,
                    new PlaceholderModel(placeholder.Id, placeholder.DistrictOwner,
                        UserBuildingsData.BuildingsMap[placeholder.Id].Template.Id,
                        placeholder.PlaceHolderStatus, placeholderType));
            }

            if (saveModel.SchemaVersion < 2)
            {
                foreach (var site in UserBuildingsData.BuildingsMap.Values)
                    if (site.IsBusy)
                        RestoreLegacyWork(site, balance, saveModel.Time * 1000L);
                return;
            }

            foreach (var entry in saveModel.Jobs)
            {
                var job = ConstructionJob.Restore(entry);
                if (job.State == ConstructionJobState.Queued)
                    QueuedJobs.Add(job);
                else
                {
                    ActiveJobs.Add(job);
                    UserBuildingsData.BuildingsMap[job.PlotId].ConstructionSeconds =
                        (int)Math.Ceiling(job.DurationMs / 1000d);
                }
            }
        }

        private void RestoreLegacyWork(BuildingModel site, ConstructionBalanceTemplate balance, long checkpointMs)
        {
            int seconds = 0;
            var type = site.Template.BuildingContext.BuildingType;
            switch (site.Construction)
            {
                case ConstructionStatus.Building:
                    balance?.TryGetBuildSeconds(type, out seconds);
                    break;
                case ConstructionStatus.Upgrading:
                    balance?.TryGetUpgradeSeconds(type, site.Level + 1, out seconds);
                    break;
                case ConstructionStatus.ClearingRubble:
                    balance?.TryGetClearSeconds(UserPlaceHolderData.PlaceHolderDataMap[site.Id], out seconds);
                    break;
            }

            var job = ConstructionJob.FromRunning(site, seconds > 0 ? seconds : site.Template.ConstructionSeconds,
                checkpointMs);
            site.ConstructionSeconds = (int)Math.Ceiling(job.DurationMs / 1000d);
            ActiveJobs.Add(job);
        }

        private readonly DialogueProgress m_dialogue;
#if UNITY_EDITOR
        private readonly DialogueSave m_savedPreview;
        private DialogueProgress m_preview;
        internal void UsePreview() => m_preview = new DialogueProgress(m_savedPreview);
        internal DialogueProgress Dialogue => m_preview ?? m_dialogue;
#else
        internal DialogueProgress Dialogue => m_dialogue;
#endif
        internal NarrativeEventLog Narrative { get; }
        internal long TimeWatermarkMs { get; set; }
        internal RestorationSave Restoration { get; private set; }

        internal bool TryIntroduceHeadquarters(long nowMs)
        {
            if (Narrative.HasIntroduction ||
                !UserBuildingsData.TryGetBuildingsByType(BuildingType.MainBuilding, out var headquarters))
                return false;

            foreach (var building in headquarters)
            {
                if (building.DistrictOwner != DistrictName.CityCore ||
                    !UserPlaceHolderData.PlaceHolderDataMap.TryGetValue(building.Id, out var plot) ||
                    plot.Status != PlaceHolderStatus.Occupied || plot.TemplateId != building.Template.Id)
                    continue;

                return Narrative.TryRecord(NarrativeEvent.Introduced(plot, building, nowMs));
            }
            return false;
        }

        internal List<ConstructionJob> ActiveJobs { get; } = new();
        internal List<ConstructionJob> QueuedJobs { get; } = new();
        public TutorialSave Tutorial { get; set; }
        public UserBuildingsData UserBuildingsData { get; } = new();
        public UserResources UserResources { get; } = new();
        public UserPlaceHolderData UserPlaceHolderData { get; } = new();

        public SaveModel ToSave(long time, int millisecond = 0, DialogueSelector selector = null)
        {
            // The first checkpoint follows legacy offline catch-up. Keep this boundary on a failed write.
            Restoration ??= new RestorationSave { TrackingStartedAtUtcMs = time * 1000L + millisecond, Receipts = new() };
            var snapshot = CaptureCity(time, millisecond);
            AttachHistory(snapshot, selector);
            return snapshot;
        }

        internal void AttachHistory(SaveModel snapshot, DialogueSelector selector)
        {
            var events = Narrative.Snapshot();
            Dialogue.Resolve(selector, events);
            Dialogue.PrepareJournal(selector, Narrative, events);
            snapshot.NarrativeEvents = events;
            snapshot.Dialogue = m_dialogue.Snapshot();
#if UNITY_EDITOR
            snapshot.PreviewDialogue = m_preview?.Snapshot() ?? m_savedPreview;
#endif
        }

        internal void StageMilestones(SaveModel snapshot, DialogueSelector selector)
        {
            // The isolated narrative preview cannot consume the city's pending story markers.
            if (Dialogue == m_dialogue)
                RestorationStory.Stage(snapshot.Restoration, snapshot.Dialogue, m_dialogue, selector);
        }

        internal void AcceptRestoration(SaveModel snapshot, bool paid)
        {
            if (snapshot.Restoration.Completed.Count != Restoration.Completed.Count)
                UserBuildingsData.Economy = new RestorationEconomy(snapshot.Restoration);
            m_dialogue.AcceptMilestones(snapshot.Dialogue);
            Restoration = snapshot.Restoration;
            if (paid)
                foreach (var resource in snapshot.Resources)
                    UserResources.SetGameResource(resource.ResourceType, resource.Amount);
        }

        // A quote reads the live city without resolving dialogue or publishing a checkpoint.
        internal SaveModel CaptureCity(long time, int millisecond)
        {
            List<PlaceHolderSaveModel> placeholders = new();

            foreach (var buildingContext in UserPlaceHolderData.PlaceHolderDataMap.Values)
            {
                placeholders.Add(new PlaceHolderSaveModel(buildingContext.DistrictOwner, buildingContext.Id, buildingContext.TemplateId,
                    buildingContext.PlaceHolderType,
                    buildingContext.Status));
            }


            List<BuildingSaveModel> buildings = new();

            foreach (var building in UserBuildingsData.BuildingsMap.Values)
            {
                buildings.Add(new BuildingSaveModel(building.DistrictOwner, building.Id, building.Template.Id,
                    building.Level, building.Construction, building.CompletesAtUtcMs));
            }

            List<ResourceSaveModel> resources = new();

            foreach (var resource in UserResources.Resources)
            {
                resources.Add(new ResourceSaveModel(resource.Key, resource.Value));
            }

            var jobs = new List<ConstructionJobSaveModel>(ActiveJobs.Count + QueuedJobs.Count);
            foreach (var job in ActiveJobs)
                jobs.Add(job.ToSave());
            foreach (var job in QueuedJobs)
                jobs.Add(job.ToSave());

            return new SaveModel(time, placeholders, buildings, resources, SaveModel.CurrentSchemaVersion,
                Tutorial, jobs, millisecond) { Restoration = Restoration.Snapshot() };
        }
    }
}
