using Data.Enum;
using Data.Interface;

namespace Data.Model
{
    public class BuildingModel
    {
        public BuildingModel(string id, DistrictName districtOwner, IBuildingTemplate template, int level,
            ConstructionStatus construction = ConstructionStatus.None, long completesAtUtcMs = 0)
        {
            Construction = construction;
            CompletesAtUtcMs = completesAtUtcMs;
            m_id = id;
            m_districtOwner = districtOwner;
            m_template = template;
            m_level = level;
        }

        private readonly string m_id;
        private DistrictName m_districtOwner;
        private IBuildingTemplate m_template;
        private int m_level;

        public string Id => m_id;
        public DistrictName DistrictOwner => m_districtOwner;
        public IBuildingTemplate Template => m_template;
        public int Level => m_level;

        public ConstructionStatus Construction { get; private set; }
        public long CompletesAtUtcMs { get; private set; }
        public bool IsBusy => Construction != ConstructionStatus.None;
        public bool IsConstructing => Construction == ConstructionStatus.Building;

        public int ConstructionSeconds { get; internal set; }

        internal void StartConstruction(ConstructionStatus status, long nowUtcMs, int? durationSeconds = null)
        {
            Construction = status;
            ConstructionSeconds = durationSeconds ?? Template.ConstructionSeconds;
            CompletesAtUtcMs = nowUtcMs + ConstructionSeconds * 1000L;
        }

        internal void CompleteConstruction()
        {
            if (Construction == ConstructionStatus.Upgrading)
                m_level++;
            Construction = ConstructionStatus.None;
            CompletesAtUtcMs = 0;
            ConstructionSeconds = 0;
        }

        public void SetTemplate(IBuildingTemplate template)
        {
            m_template = template;
        }

        public void SetLevel(int level)
        {
            m_level = level;
        }

        public void SerDistrict(DistrictName districtOwner)
        {
            m_districtOwner = districtOwner;
        }
    }
}
