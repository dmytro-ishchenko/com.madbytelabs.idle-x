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
        public Sprite BuildingRequirement => m_buildingRequirement;
        public Sprite Production => m_production;
        public Sprite Storage => m_storage;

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
