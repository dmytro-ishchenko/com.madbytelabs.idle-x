using System;
using Data.Enum;
using UnityEngine;

namespace Data.Persistent
{
    [Serializable]
    public class BuildingSaveModel
    {
        [SerializeField] private string m_id;
        [SerializeField] private DistrictName m_districtOwner;
        [SerializeField] private string m_buildingTemplateId;
        [SerializeField] private int m_level;

        public BuildingSaveModel(DistrictName districtOwner, string id, string buildingTemplateId, int level,
            ConstructionStatus construction = ConstructionStatus.None, long completesAtUtcMs = 0)
        {
            Construction = construction;
            CompletesAtUtcMs = completesAtUtcMs;
            m_id = id;
            m_districtOwner = districtOwner;
            m_buildingTemplateId = buildingTemplateId;
            m_level = level;
        }

        public string Id => m_id;
        public DistrictName DistrictOwner => m_districtOwner;
        public string BuildingTemplateId => m_buildingTemplateId;
        public int Level => m_level;
        public ConstructionStatus Construction { get; }
        public long CompletesAtUtcMs { get; }
#if UNITY_EDITOR
        public void SetBuildingId(string buildingTemplateId)
        {
            m_buildingTemplateId = buildingTemplateId;
        }

        public void SetLevel(int level)
        {
            m_level = level;
        }
#endif
    }
}
