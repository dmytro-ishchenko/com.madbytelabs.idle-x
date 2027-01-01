using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Data.ContentLibrary;
using Data.Enum;
using Data.Model;
using Data.Narrative;
using Data.Persistent;
using Newtonsoft.Json;
using UnityEngine;

namespace Data.Loader
{
    internal class UserDataLoader
    {
        private readonly ISerializer<string> m_serializer = new JsonSerializer();
        private readonly string m_path;
        private bool m_primaryValid;
        private bool m_recoveredTemporary;
        // A later read cannot make progress from a fallback session safe to write.
        private bool m_writeBlocked;

        public UserDataLoader(string path = null)
        {
            m_path = path ?? Path.Combine(DataPath.UserDataPath, "SaveModel.json");
        }

        public SaveModel Load(IAssetLibrary assets)
        {
            m_recoveredTemporary = false;
            var primary = Read(m_path, assets);
            m_primaryValid = primary != null;
            if (m_primaryValid)
            {
                return primary;
            }

            var backup = Read(m_path + ".bak", assets);
            if (backup != null)
            {
                return backup;
            }

            var temporary = Read(m_path + ".tmp", assets);
            m_recoveredTemporary = temporary != null;
            return temporary;
        }

        public bool Save(SaveModel data)
        {
            if (m_writeBlocked)
            {
                return false;
            }

            if (data.SchemaVersion == SaveModel.CurrentSchemaVersion && !data.HasValidRestoration())
            {
                Debug.LogWarning("Invalid Restoration progress. Keeping the previous city checkpoint.");
                return false;
            }

            var temporary = m_path + ".tmp";
            var backup = m_path + ".bak";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(m_path));
                var bytes = Encoding.UTF8.GetBytes(m_serializer.Serialize(data));
                if (m_recoveredTemporary)
                {
                    // Protect the only readable checkpoint before reusing the staging path.
                    Commit(temporary, backup, null);
                    m_recoveredTemporary = false;
                }

                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                Commit(temporary, m_path, m_primaryValid ? backup : null);
                m_primaryValid = true;
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                               JsonException or NotSupportedException)
            {
                Debug.LogWarning($"Could not save game progress: {exception.Message}");
                return false;
            }
        }

        private static void Commit(string source, string destination, string backup)
        {
            if (File.Exists(destination))
            {
                File.Replace(source, destination, backup);
            }
            else
            {
                File.Move(source, destination);
            }
        }

        private SaveModel Read(string path, IAssetLibrary assets)
        {
            string json = null;
            try
            {
                // File.Exists also returns false for access errors. Only missing files are safe to ignore.
                json = File.ReadAllText(path);
                var save = m_serializer.Deserialize(json);
                if (save?.SchemaVersion > SaveModel.CurrentSchemaVersion)
                {
                    BlockNewerSave(path);
                    return null;
                }

                if (IsValid(save, assets))
                {
                    return save;
                }

                Debug.LogWarning($"Rejected invalid game save {Path.GetFileName(path)}.");
            }
            catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                return null;
            }
            catch (JsonException exception)
            {
                // Newer event payloads can fail typed deserialization before the version check.
                if (RequiresNewerVersion(json))
                {
                    BlockNewerSave(path);
                    return null;
                }
                Debug.LogWarning($"Invalid JSON in {Path.GetFileName(path)}: {exception.Message}");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                               NotSupportedException)
            {
                m_writeBlocked = true;
                Debug.LogWarning($"Could not read {Path.GetFileName(path)}. " +
                                 $"Saving is disabled for this session: {exception.Message}");
            }

            return null;
        }

        private void BlockNewerSave(string path)
        {
            m_writeBlocked = true;
            Debug.LogWarning($"{Path.GetFileName(path)} requires a newer game version. " +
                             "Saving is disabled for this session.");
        }

        private static bool RequiresNewerVersion(string json)
        {
            try
            {
                var header = JsonConvert.DeserializeAnonymousType(json, new { SchemaVersion = 0 });
                return header?.SchemaVersion > SaveModel.CurrentSchemaVersion;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static bool IsValid(SaveModel save, IAssetLibrary assets)
        {
            if (save == null || save.SchemaVersion < 0 || save.SchemaVersion > SaveModel.CurrentSchemaVersion ||
                save.Time <= 0 || save.Millisecond is < 0 or > 999 ||
                save.Time > (long.MaxValue - save.Millisecond) / 1000 ||
                save.Buildings == null || save.PlaceHolders == null || save.Resources == null)
                return false;

            var buildings = new Dictionary<string, BuildingSaveModel>();
            var headquarters = 0;
            foreach (var entry in save.Buildings)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Id) || entry.Level < 1 ||
                    !System.Enum.IsDefined(typeof(ConstructionStatus), entry.Construction) ||
                    (entry.Construction == ConstructionStatus.None ? entry.CompletesAtUtcMs != 0 : entry.CompletesAtUtcMs <= 0) ||
                    string.IsNullOrEmpty(entry.BuildingTemplateId) ||
                    !assets.TryGetBuildingTemplate(entry.BuildingTemplateId, out var template) ||
                    !assets.TryGetDistrict(entry.DistrictOwner, out _) || !buildings.TryAdd(entry.Id, entry))
                    return false;
                if (entry.DistrictOwner == DistrictName.CityCore && template.BuildingContext.BuildingType == BuildingType.MainBuilding)
                    headquarters++;
            }

            var plots = new Dictionary<string, PlaceHolderSaveModel>();
            foreach (var plot in save.PlaceHolders)
            {
                if (plot == null || string.IsNullOrEmpty(plot.Id) ||
                    !buildings.TryGetValue(plot.Id, out var building) || !plots.TryAdd(plot.Id, plot) ||
                    building.DistrictOwner != plot.DistrictOwner ||
                    !System.Enum.IsDefined(typeof(PlaceHolderStatus), plot.PlaceHolderStatus) ||
                    !System.Enum.IsDefined(typeof(PlaceHolderType), plot.PlaceHolderType))
                    return false;
            }

            return headquarters == 1 && plots.Count == buildings.Count && save.HasValidRestoration() &&
                   (save.SchemaVersion < 2 || ValidJobs(save, assets, buildings, plots)) &&
                   (save.SchemaVersion < 3 || ValidNarrative(save, plots)) &&
                   (save.SchemaVersion < 4 || save.Dialogue != null && save.Dialogue.IsValid(save.NarrativeEvents, save.SchemaVersion)) &&
                   save.Resources.All(resource => resource != null && float.IsFinite(resource.Amount) &&
                       resource.Amount >= 0 && assets.TryGetGameResource(resource.ResourceType, out _)) &&
                   save.Resources.Select(resource => resource.ResourceType).Distinct().Count() == save.Resources.Count;
        }

        private static bool ValidNarrative(SaveModel save, Dictionary<string, PlaceHolderSaveModel> plots)
        {
            if (save.NarrativeEvents == null)
                return false;

            // ValidJobs has checked the IDs of all unfinished jobs. A completion cannot share one.
            var ids = new HashSet<string>(save.Jobs.Select(job => job.JobId), StringComparer.OrdinalIgnoreCase);
            long checkpoint = save.Time * 1000L + save.Millisecond;
            foreach (var entry in save.NarrativeEvents)
            {
                if (entry == null || !ids.Add(entry.EventId) || entry.EventKey == null ||
                    entry.OccurredAtUtcMs <= 0 || entry.OccurredAtUtcMs > checkpoint ||
                    entry.ContentVersion < 1 || entry.CycleId < 1 ||
                    string.IsNullOrEmpty(entry.PlotId) || !plots.TryGetValue(entry.PlotId, out var plot) ||
                    plot.DistrictOwner != entry.District || !System.Enum.IsDefined(typeof(PlaceHolderType), entry.PlotType) ||
                    !ValidSnapshot(entry))
                    return false;
            }
            return true;
        }

        private static bool ValidSnapshot(NarrativeEvent entry)
        {
            bool intro = entry.Kind == NarrativeEventKind.HeadquartersIntroduced;
            if (!intro && (!Guid.TryParseExact(entry.EventId, "N", out var id) || id == Guid.Empty ||
                           entry.Source is not (NarrativeEventSource.Player or NarrativeEventSource.OfflineCompletion)))
                return false;

            if (entry.Kind == NarrativeEventKind.RubbleCleared)
                return entry.PreviousPlotStatus is PlaceHolderStatus.Locked or PlaceHolderStatus.Blocked &&
                       entry.Type == null && entry.InstanceId == null && entry.TemplateId == null &&
                       entry.PreviousLevel == 0 && entry.TargetLevel == 0;

            // A plot may since have been rebuilt with a different template.
            if (entry.InstanceId != entry.PlotId || string.IsNullOrWhiteSpace(entry.TemplateId) ||
                !entry.Type.HasValue || !System.Enum.IsDefined(typeof(BuildingType), entry.Type.Value) ||
                entry.Type == BuildingType.DestroyedBuilding)
                return false;

            if (entry.Kind == NarrativeEventKind.Built)
                return entry.PreviousPlotStatus == PlaceHolderStatus.Unlocked && entry.Type != BuildingType.MainBuilding &&
                       entry.PreviousLevel == 0 && entry.TargetLevel == 1;

            if (entry.PreviousPlotStatus != PlaceHolderStatus.Occupied || entry.PreviousLevel < 1)
                return false;

            return entry.Kind switch
            {
                NarrativeEventKind.HeadquartersIntroduced => entry.EventId == NarrativeEvent.HeadquartersKey &&
                    entry.District == DistrictName.CityCore && entry.Type == BuildingType.MainBuilding &&
                    entry.Source == NarrativeEventSource.CityEntry && entry.TargetLevel == entry.PreviousLevel,
                NarrativeEventKind.Upgraded => entry.TargetLevel == entry.PreviousLevel + 1L,
                NarrativeEventKind.Dismantled => entry.Source == NarrativeEventSource.Player &&
                    entry.Type != BuildingType.MainBuilding && entry.TargetLevel == 0,
                _ => false
            };
        }

        private static bool ValidJobs(SaveModel save, IAssetLibrary assets,
            Dictionary<string, BuildingSaveModel> buildings, Dictionary<string, PlaceHolderSaveModel> plots)
        {
            if (save.Jobs == null)
                return false;

            long checkpoint = save.Time * 1000L + save.Millisecond;
            var ids = new HashSet<Guid>();
            var reserved = new HashSet<string>();
            int active = 0;
            foreach (var job in save.Jobs)
            {
                if (job == null || !Guid.TryParseExact(job.JobId, "N", out var id) || id == Guid.Empty ||
                    !ids.Add(id) ||
                    string.IsNullOrWhiteSpace(job.PlotId) || !reserved.Add(job.PlotId) ||
                    !buildings.TryGetValue(job.PlotId, out var site) || job.DistrictOwner != site.DistrictOwner ||
                    job.QueuedAtUtcMs < 0 || job.QueuedAtUtcMs > checkpoint ||
                    job.CompletesAtUtcMs != site.CompletesAtUtcMs)
                    return false;

                bool paid = job.State == ConstructionJobState.Active;
                if (paid)
                {
                    if (job.StartedAtUtcMs < job.QueuedAtUtcMs || job.StartedAtUtcMs > checkpoint ||
                        job.CompletesAtUtcMs <= job.StartedAtUtcMs ||
                        job.CompletesAtUtcMs - job.StartedAtUtcMs > int.MaxValue * 1000L)
                        return false;
                    active++;
                }
                else if (job.State != ConstructionJobState.Queued || job.StartedAtUtcMs != 0 ||
                         site.Construction != ConstructionStatus.None)
                    return false;

                var status = plots[job.PlotId].PlaceHolderStatus;
                assets.TryGetBuildingTemplate(site.BuildingTemplateId, out var current);
                var type = current.BuildingContext.BuildingType;
                switch (job.Kind)
                {
                    case ConstructionJobKind.Build:
                        if (job.CurrentLevel != 0 || job.TargetLevel != 1 ||
                            string.IsNullOrEmpty(job.BuildingTemplateId) ||
                            !assets.TryGetBuildingTemplate(job.BuildingTemplateId, out var target) ||
                            target.BuildingContext.BuildingType is BuildingType.MainBuilding or BuildingType.DestroyedBuilding)
                            return false;
                        if (paid && (site.Construction != ConstructionStatus.Building || site.Level != 1 ||
                                     status != PlaceHolderStatus.Occupied || site.BuildingTemplateId != job.BuildingTemplateId))
                            return false;
                        if (!paid && (status != PlaceHolderStatus.Unlocked || type != BuildingType.DestroyedBuilding))
                            return false;
                        break;
                    case ConstructionJobKind.Upgrade:
                        if (status != PlaceHolderStatus.Occupied || type == BuildingType.DestroyedBuilding ||
                            site.BuildingTemplateId != job.BuildingTemplateId || job.CurrentLevel != site.Level ||
                            job.TargetLevel != site.Level + 1 || paid && site.Construction != ConstructionStatus.Upgrading)
                            return false;
                        break;
                    case ConstructionJobKind.ClearRubble:
                        if (job.CurrentLevel != 0 || job.TargetLevel != 0 || job.BuildingTemplateId != null ||
                            type != BuildingType.DestroyedBuilding || paid && site.Construction != ConstructionStatus.ClearingRubble ||
                            !(status == PlaceHolderStatus.Blocked ||
                              status == PlaceHolderStatus.Locked && site.DistrictOwner == DistrictName.CityCore))
                            return false;
                        break;
                    default:
                        return false;
                }
            }

            // Capacity may have changed since the last save. Never discard paid work to fit it.
            return active == buildings.Values.Count(site => site.Construction != ConstructionStatus.None);
        }
    }
}
