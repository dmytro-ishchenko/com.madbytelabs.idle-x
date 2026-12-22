using Data.ContentLibrary.Templates.Context.Building;
using Data.Interface;
using UnityEditor;
using UnityEngine;

namespace Data.ContentLibrary.Templates
{
    public class BuildingTemplate : ScriptableObject, IBuildingTemplate
    {
        [SerializeField] private string m_id;
        [SerializeField] private string m_name;
        [SerializeField] private string m_description;
        [SerializeField] private string m_shortDescription;
        [SerializeField, Min(1)] private int m_constructionSeconds = 3;
        [SerializeField] private GameObject m_view;
        [SerializeField] private Sprite m_icon;
        [SerializeField] private Sprite m_iconWide;
        [SerializeField] private Sprite m_iconSmall;
        [SerializeField] BuildingContext m_buildingContext;
        public string Id => m_id;

        public string Name => m_name;
        public string Description => m_description;
        public string ShortDescription => m_shortDescription;
        public int ConstructionSeconds => Mathf.Max(1, m_constructionSeconds);
        public GameObject View => m_view;
        public Sprite Icon => m_icon;
        public Sprite IconWide => m_iconWide;
        public Sprite IconSmall => m_iconSmall != null ? m_iconSmall : m_icon;
        public BuildingContext BuildingContext => m_buildingContext;


#if UNITY_EDITOR
        public void SetId(string id)
        {
            m_id = id;
            EditorUtility.SetDirty(this);
        }
#endif
    }
}
