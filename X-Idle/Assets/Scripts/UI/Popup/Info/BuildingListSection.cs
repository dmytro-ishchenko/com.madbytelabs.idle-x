using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI.Popup.Info
{
    internal sealed class BuildingListSection : MonoBehaviour
    {
        [SerializeField] private BuildingListRow m_item;
        [SerializeField] private BuildingListRow m_child;
        [SerializeField] private GameObject m_empty;
        private readonly List<BuildingListRow> m_items = new();
        private readonly List<BuildingListRow> m_children = new();
        private int m_itemCount;
        private int m_childCount;

        private void Awake()
        {
            // The first rows double as editable samples in Prefab Mode.
            m_items.Add(m_item);
            if (m_child != null)
                m_children.Add(m_child);
        }

        internal void Begin()
        {
            m_itemCount = m_childCount = 0;
        }

        internal BuildingListRow Add(string title, string value, Sprite icon, Action click = null,
            bool child = false, string storage = null, Color? color = null)
        {
            int position = m_itemCount + m_childCount;
            var pool = child ? m_children : m_items;
            int index = child ? m_childCount++ : m_itemCount++;
            if (index == pool.Count)
            {
                var template = child ? m_child : m_item;
                pool.Add(Instantiate(template, transform));
            }

            var row = pool[index];
            if (row.transform.GetSiblingIndex() != position)
                row.transform.SetSiblingIndex(position);
            row.Bind(title, value, icon, click, position == 0, storage, color);
            return row;
        }

        internal void Finish()
        {
            for (int i = m_itemCount; i < m_items.Count; i++)
                m_items[i].Hide();
            for (int i = m_childCount; i < m_children.Count; i++)
                m_children[i].Hide();
            if (m_empty != null)
                m_empty.SetActive(m_itemCount == 0);
        }
    }
}
