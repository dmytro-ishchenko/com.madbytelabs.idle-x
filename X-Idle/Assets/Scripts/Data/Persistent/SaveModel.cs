using System;
using System.Collections.Generic;
using Data.Narrative;
using Data.Restoration;
using Newtonsoft.Json;
using UnityEngine;

namespace Data.Persistent
{
    [Serializable]
    public class SaveModel
    {
        internal const int RestorationSchemaVersion = 7;
        internal const int DeliverySchemaVersion = 8;
        internal const int CurrentSchemaVersion = DeliverySchemaVersion;
        [SerializeField] private List<PlaceHolderSaveModel> m_placeholders;
        [SerializeField] private List<BuildingSaveModel> m_buildings;
        [SerializeField] private List<ResourceSaveModel> m_resources;

        public SaveModel(long time, List<PlaceHolderSaveModel> placeholders, List<BuildingSaveModel> buildings,
            List<ResourceSaveModel> resources, int schemaVersion = 0, TutorialSave tutorial = null,
            List<ConstructionJobSaveModel> jobs = null, int millisecond = 0)
        {
            Time = time;
            Millisecond = millisecond;
            Jobs = jobs;
            SchemaVersion = schemaVersion;
            Tutorial = tutorial;
            m_placeholders = placeholders;
            m_buildings = buildings;
            m_resources = resources;
        }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)] internal RestorationSave Restoration { get; set; }
        internal bool HasValidRestoration() => SchemaVersion < RestorationSchemaVersion ||
            Restoration != null && (SchemaVersion < DeliverySchemaVersion || Restoration.Receipts != null) &&
            Restoration.IsValid(Time * 1000L + Millisecond);

        [JsonProperty] internal List<NarrativeEvent> NarrativeEvents { get; set; }
        [JsonProperty] internal DialogueSave Dialogue { get; set; }
#if UNITY_EDITOR
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)] internal DialogueSave PreviewDialogue { get; set; }
#endif
        public int SchemaVersion { get; }
        public TutorialSave Tutorial { get; }
        public long Time { get; }
        public int Millisecond { get; }
        public List<ConstructionJobSaveModel> Jobs { get; }
        public List<PlaceHolderSaveModel> PlaceHolders => m_placeholders;
        public List<BuildingSaveModel> Buildings => m_buildings;
        public List<ResourceSaveModel> Resources => m_resources;
    }
}
