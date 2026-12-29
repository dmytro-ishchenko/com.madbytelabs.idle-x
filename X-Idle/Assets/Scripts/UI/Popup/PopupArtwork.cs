using System;
using Data.Enum;
using UnityEngine;

namespace UI.Popup
{
    internal sealed class PopupArtwork : ScriptableObject
    {
        [SerializeField] private Entry[] m_replacements;
        [SerializeField] private ResourceIcon[] m_resources;
        [SerializeField] private Sprite m_buildingRequirement;
        [SerializeField] private Sprite m_production;
        [SerializeField] private Sprite m_storage;
        [SerializeField] private Sprite m_workDuration;
        [SerializeField] private Sprite m_Frame;
        [SerializeField] private Sprite m_Rows;
        [SerializeField] private Sprite m_Level;
        [SerializeField] private Sprite m_Focus;
        [SerializeField] private Sprite m_Close;
        [SerializeField] private Sprite m_Olive;
        [SerializeField] private Sprite m_Amber;
        [SerializeField] private TMPro.TMP_FontAsset m_Heading;
        [SerializeField] private TMPro.TMP_FontAsset m_Body;
        [SerializeField] private TMPro.TMP_FontAsset m_Number;

        public Sprite Frame => m_Frame;
        public Sprite Rows => m_Rows;
        public Sprite Level => m_Level;
        public Sprite Focus => m_Focus;
        public Sprite Close => m_Close;
        public Sprite Olive => m_Olive;
        public Sprite Amber => m_Amber;
        public TMPro.TMP_FontAsset Heading => m_Heading;
        public TMPro.TMP_FontAsset Body => m_Body;
        public TMPro.TMP_FontAsset Number => m_Number;
        public Sprite BuildingRequirement => m_buildingRequirement;
        public Sprite Production => m_production;
        public Sprite Storage => m_storage;
        public Sprite WorkDuration => m_workDuration;

        public Sprite Resolve(Sprite original)
        {
            if (original == null)
                return null;

            foreach (var entry in m_replacements)
                if (entry.Original == original)
                    return entry.Replacement;

            return original;
        }

        public Sprite GetResource(GameResourceType type)
        {
            foreach (var resource in m_resources)
                if (resource.Type == type)
                    return Resolve(resource.Icon);

            return null;
        }

        [Serializable]
        private struct Entry
        {
            public Sprite Original;
            public Sprite Replacement;
        }

        [Serializable]
        private struct ResourceIcon
        {
            public GameResourceType Type;
            public Sprite Icon;
        }
    }
}
