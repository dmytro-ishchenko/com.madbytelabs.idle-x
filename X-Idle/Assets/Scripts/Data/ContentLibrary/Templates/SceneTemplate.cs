using System.Collections.Generic;
using Data.ContentLibrary.Templates.Context;
using Data.Enum;
using UnityEngine;

namespace Data.ContentLibrary.Templates
{
    public class SceneTemplate : ScriptableObject
    {
        [SerializeField] private DistrictName m_districtName;

        [SerializeField] private bool isActive;
        [SerializeField] private Sprite m_activeIcon;
        [SerializeField] private Sprite m_lockedIcon;
        [SerializeField] private List<SceneBuildingContext> sceneBuildings = new();

        public DistrictName DistrictName => m_districtName;
        public bool IsActive => isActive;
        public Sprite ActiveIcon => m_activeIcon;
        public Sprite LockedIcon => m_lockedIcon;
        public List<SceneBuildingContext> SceneBuildings => sceneBuildings;

        public void AddSceneBuilding(SceneBuildingContext sceneBuildingContext)
        {
            sceneBuildings.Add(sceneBuildingContext);
        }
    }
}
