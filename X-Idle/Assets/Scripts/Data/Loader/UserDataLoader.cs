using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Data.ContentLibrary;
using Data.Enum;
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
        private bool m_newerPrimary;

        public UserDataLoader(string path = null)
        {
            m_path = path ?? Path.Combine(DataPath.UserDataPath, "SaveModel.json");
        }

        public SaveModel Load(IAssetLibrary assets)
        {
            m_newerPrimary = false;
            var primary = Read(m_path, assets, primary: true);
            m_primaryValid = primary != null;
            return primary ?? Read(m_path + ".bak", assets) ?? Read(m_path + ".tmp", assets);
        }

        public bool Save(SaveModel data)
        {
            if (m_newerPrimary)
                return false;

            var temporary = m_path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(m_path));
                var bytes = Encoding.UTF8.GetBytes(m_serializer.Serialize(data));
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                if (File.Exists(m_path))
                    File.Replace(temporary, m_path, m_primaryValid ? m_path + ".bak" : null);
                else
                    File.Move(temporary, m_path);

                m_primaryValid = true;
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                Debug.LogWarning($"Could not save game progress: {exception.Message}");
                return false;
            }
        }

        private SaveModel Read(string path, IAssetLibrary assets, bool primary = false)
        {
            try
            {
                if (!File.Exists(path))
                    return null;

                var save = m_serializer.Deserialize(File.ReadAllText(path));
                if (primary && save?.SchemaVersion > SaveModel.CurrentSchemaVersion)
                {
                    m_newerPrimary = true;
                    Debug.LogWarning("The primary save requires a newer game version. Saving is disabled for this session.");
                    return null;
                }

                if (IsValid(save, assets))
                    return save;

                Debug.LogWarning($"Rejected invalid game save {Path.GetFileName(path)}.");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                Debug.LogWarning($"Could not read game save {Path.GetFileName(path)}: {exception.Message}");
            }

            return null;
        }

        private static bool IsValid(SaveModel save, IAssetLibrary assets)
        {
            if (save == null || save.SchemaVersion < 0 || save.SchemaVersion > SaveModel.CurrentSchemaVersion ||
                save.Time <= 0 || save.Buildings == null || save.PlaceHolders == null || save.Resources == null)
                return false;

            var buildings = new Dictionary<string, BuildingSaveModel>();
            var headquarters = 0;
            foreach (var entry in save.Buildings)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Id) || entry.Level < 1 ||
                    string.IsNullOrEmpty(entry.BuildingTemplateId) ||
                    !assets.TryGetBuildingTemplate(entry.BuildingTemplateId, out var template) ||
                    !assets.TryGetDistrict(entry.DistrictOwner, out _) || !buildings.TryAdd(entry.Id, entry))
                    return false;
                if (entry.DistrictOwner == DistrictName.CityCore && template.BuildingContext.BuildingType == BuildingType.MainBuilding)
                    headquarters++;
            }

            var plots = new HashSet<string>();
            foreach (var plot in save.PlaceHolders)
            {
                if (plot == null || string.IsNullOrEmpty(plot.Id) ||
                    !buildings.TryGetValue(plot.Id, out var building) || !plots.Add(plot.Id) ||
                    building.DistrictOwner != plot.DistrictOwner ||
                    !System.Enum.IsDefined(typeof(PlaceHolderStatus), plot.PlaceHolderStatus) ||
                    !System.Enum.IsDefined(typeof(PlaceHolderType), plot.PlaceHolderType))
                    return false;
            }

            return headquarters == 1 && plots.Count == buildings.Count &&
                   save.Resources.All(resource => resource != null && float.IsFinite(resource.Amount) &&
                       resource.Amount >= 0 && assets.TryGetGameResource(resource.ResourceType, out _)) &&
                   save.Resources.Select(resource => resource.ResourceType).Distinct().Count() == save.Resources.Count;
        }
    }
}
