using Data.Enum;
using Data.Interface;

namespace Data.Model
{
    public class BuildingModel
    {
        public BuildingModel(string id, DistrictName districtOwner, IBuildingTemplate template, int level)
        {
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
