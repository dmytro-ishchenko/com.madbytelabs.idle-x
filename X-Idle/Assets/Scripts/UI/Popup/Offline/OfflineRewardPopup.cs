using MadByteLabs.Localization;
using K = MadByteLabs.Localization.LocKeys;
using System;
using System.Collections.Generic;
using Data.Model;
using Data.Model.Popup;
using UI.Config;
using UI.Controller;
using Data.Utility;
using TMPro;
using UI.Event.Context;
using UI.Popup.Info;
using UnityEngine;

namespace UI.Popup.Offline
{
    internal class OfflineRewardPopup : BasePopup
    {
        private static readonly Color Cream = new Color32(242, 221, 186, 255);
        [SerializeField] private TMP_Text m_timeLabel;
        [SerializeField] private BlockModel m_resourcesBlock;
        [SerializeField] private BlockModel m_storageBlock;
        [SerializeField] private GameObject m_storageDivider;

        private BlockModel m_workBlock;
        private GameObject m_workDivider;
        private readonly List<InfoElement> m_views = new();

        public override void Show(IShowPopupContext context, Action complete = null)
        {
            if (context is not ShowOfflineRewardContext report)
                return;

            Populate(report.OfflineReward);
            base.Show(context, complete);
        }

        internal void PrepareBehindCurtains(OfflineReward model)
        {
            Populate(model);
            PrepareLayout();
            EnablePopup(true, interactable: false);
        }

        internal void Activate() => EnablePopup(true);

        private void Populate(OfflineReward model)
        {
            ClearPopup();
            long seconds = model.Time;
            m_timeLabel.text = $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";

            m_resourcesBlock.Panel.transform.Find("Heading").GetComponentInChildren<TMP_Text>(true).text = Loc.Get(K.Offline.Gained);
            PopulateWork(model);

            foreach (var entry in model.ResourceRewardModels)
                AddRow(m_resourcesBlock, entry.Icon, UiNames.Resource(entry.ResourceType), $"+{DataUtility.ValueToString(entry.Amount)}");

            if (model.ResourceRewardModels.Count == 0)
                AddRow(m_resourcesBlock, null, Loc.Get(K.Offline.Empty), string.Empty);

            bool hasStorage = model.Storage.Count != 0;
            m_storageBlock.Panel.SetActive(hasStorage);
            if (m_storageDivider != null)
                m_storageDivider.SetActive(hasStorage);
            foreach (var entry in model.Storage)
            {
                string amount = DataUtility.ValueToString(entry.Amount);
                string capacity = DataUtility.ValueToString(entry.Capacity);
                AddRow(m_storageBlock, entry.Icon, UiNames.Resource(entry.ResourceType), $"{amount} / {capacity}");
            }
        }

        private void PopulateWork(OfflineReward model)
        {
            bool show = model.CompletedJobs.Count > 0 || model.StartedJobs.Count > 0 ||
                        model.CompletedObjectives.Count > 0;
            if (show && m_workBlock == null)
            {
                // Reuse the report's existing responsive section before binding its resource rows.
                var source = m_resourcesBlock.Panel.transform;
                var panel = Instantiate(source.gameObject, source.parent);
                panel.name = "City Work";
                panel.transform.SetSiblingIndex(source.GetSiblingIndex());
                var row = panel.GetComponentInChildren<InfoElement>(true);
                m_workBlock = new BlockModel { Root = row.transform.parent, Panel = panel, ResourceSource = row };
                m_workDivider = Instantiate(m_storageDivider, source.parent);
                m_workDivider.transform.SetSiblingIndex(source.GetSiblingIndex());
            }
            if (m_workBlock == null)
                return;

            m_workBlock.Panel.transform.Find("Heading").GetComponentInChildren<TMP_Text>(true).text = Loc.Get(K.Offline.Work);
            m_workBlock.Panel.SetActive(show);
            m_workDivider.SetActive(show);
            foreach (var objectiveId in model.CompletedObjectives)
                AddRow(m_workBlock, UIConfig.Instance.TutorialArtwork.BuildingRequirement,
                    Loc.Get(K.Offline.Restoration, UiNames.Objective(objectiveId)), Loc.Get(K.Offline.Complete));
            foreach (var job in model.CompletedJobs)
                AddWork(job, job.Kind switch
                {
                    ConstructionJobKind.Upgrade => Loc.Get(K.Common.Upgraded),
                    ConstructionJobKind.ClearRubble => Loc.Get(K.Offline.Cleared),
                    _ => Loc.Get(K.Common.Built)
                });
            foreach (var job in model.StartedJobs)
                AddWork(job, Loc.Get(K.Offline.Started));
        }

        private void AddWork(ConstructionJob job, string result) =>
            AddRow(m_workBlock, UIConfig.Instance.WorkIcon(job.Kind),
                $"{WorkDisplay.Title(job)}\n<size=80%>{WorkDisplay.District(job)}</size>", result);

        public override void Close(Action complete = null)
        {
            ClearPopup();
            base.Close(complete);
        }

        protected override void ClearPopup()
        {
            foreach (var view in m_views)
            {
                view.gameObject.SetActive(false);
                Destroy(view.gameObject);
            }
            m_views.Clear();
        }

        private void AddRow(BlockModel block, Sprite icon, string name, string value)
        {
            InfoElement view = Instantiate(block.ResourceSource, block.Root);
            view.Init(PopupSprite(icon), name, value, Cream);
            view.ShowSeparator(m_views.Exists(item => item.transform.parent == block.Root));
            view.gameObject.SetActive(true);
            m_views.Add(view);
        }

        [Serializable]
        private class BlockModel
        {
            public Transform Root;
            public InfoElement ResourceSource;
            public GameObject Panel;
        }
    }
}
