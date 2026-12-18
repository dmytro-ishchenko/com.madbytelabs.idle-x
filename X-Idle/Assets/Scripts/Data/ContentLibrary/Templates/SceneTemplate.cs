using System.Collections.Generic;
using Data.ContentLibrary.Templates.Context;
using Data.Enum;
using UnityEngine;

namespace Data.ContentLibrary.Templates
{
    public class SceneTemplate : ScriptableObject
    {
        [SerializeField] private DistrictName m_districtName;
        [SerializeField] private string m_description;
        [SerializeField] private bool isActive;
        [SerializeField] private Sprite m_bigIcon;
        [SerializeField] private Sprite m_cityInfoIcon;
        [SerializeField] private Sprite m_activeIcon;
        [SerializeField] private Sprite m_lockedIcon;
        [SerializeField] private List<SceneBuildingContext> sceneBuildings = new();

        public DistrictName DistrictName => m_districtName;
        public string Description => m_description;
        public bool IsActive => isActive;

        public Sprite BigIcon => m_bigIcon;
        public Sprite CityInfoIcon => m_cityInfoIcon != null ? m_cityInfoIcon : m_bigIcon;
        public Sprite ActiveIcon => m_activeIcon;
        public Sprite LockedIcon => m_lockedIcon;
        public List<SceneBuildingContext> SceneBuildings => sceneBuildings;

        public void AddSceneBuilding(SceneBuildingContext sceneBuildingContext)
        {
            sceneBuildings.Add(sceneBuildingContext);
        }
    }
}
