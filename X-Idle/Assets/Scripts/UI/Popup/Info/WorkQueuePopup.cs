using System.Collections.Generic;
using Data.Model;
using TMPro;
using UI.Config;
using UI.Controller;
using UnityEngine;

namespace UI.Popup.Info
{
    internal sealed class WorkQueuePopup : BuildingListPopup
    {
        [SerializeField] private BuildingListSection m_crews;
        [SerializeField] private BuildingListSection m_waiting;
        [SerializeField] private TMP_Text m_crewsHeading;
        [SerializeField] private TMP_Text m_waitingHeading;
        [SerializeField] private TMP_Text m_caption;
        private readonly List<(ConstructionJob job, BuildingListRow row, long seconds)> m_timers = new();
        private string m_confirmId;

        internal Transform CrewsTarget => m_crewsHeading.transform;
        internal Transform WaitingTarget => m_waitingHeading.transform;

        protected override void Populate()
        {
            m_data.OnConstructionChanged += Refresh;
            Refresh();
        }

        protected override void ClearPopup()
        {
            if (m_data != null)
                m_data.OnConstructionChanged -= Refresh;
            m_timers.Clear();
            m_confirmId = null;
            base.ClearPopup();
        }

        private void Refresh()
        {
            m_confirmId = null;
            m_timers.Clear();
            m_crewsHeading.text = $"CREWS    {m_data.ActiveJobs.Count}/{m_data.CrewCount}";
            m_crews.Begin();
            foreach (var job in m_data.ActiveJobs)
            {
                var row = m_crews.Add(Title(job), string.Empty, UIConfig.Instance.WorkIcon(job.Kind),
                    () => Visit(m_data.UserBuildingsData.BuildingsMap[job.PlotId]), color: WorkDisplay.Gold);
                m_timers.Add((job, row, -1));
            }
            m_crews.Finish();
            RefreshWaiting();
            UpdateClocks();
        }

        private static string Title(ConstructionJob job) =>
            $"{WorkDisplay.Title(job)}\n<size=80%>{WorkDisplay.District(job)}</size>";

        private void RefreshWaiting()
        {
            var queue = m_data.QueuedJobs;
            bool enabledQueue = m_data.QueueCapacity > 0 || queue.Count > 0;
            m_waitingHeading.transform.parent.gameObject.SetActive(enabledQueue);
            m_waiting.gameObject.SetActive(enabledQueue);
            m_waitingHeading.text = $"WAITING    {queue.Count}/{m_data.QueueCapacity}";
            m_caption.text = m_confirmId != null ? "Tap again to cancel the selected order"
                : queue.Count > 0 && m_data.ActiveJobs.Count < m_data.CrewCount ? "Waiting for resources or requirements"
                : m_data.ActiveJobs.Count > 0 ? "Select active work to visit its plot"
                : "Resources are spent when a crew starts work";
            m_waiting.Begin();
            for (int i = 0; i < queue.Count; i++)
            {
                var job = queue[i];
                bool confirm = m_confirmId == job.JobId;
                m_waiting.Add($"#{i + 1}  {Title(job)}", confirm ? "Confirm cancel" : "Cancel",
                    UIConfig.Instance.WorkIcon(job.Kind), () => Cancel(job),
                    color: confirm ? new Color32(255, 156, 121, 255) : WorkDisplay.Cream);
            }
            m_waiting.Finish();
            FinishRows();
        }

        private void Cancel(ConstructionJob job)
        {
            if (job.State != ConstructionJobState.Queued || m_data == null)
                return;
            if (m_confirmId == job.JobId)
            {
                m_data.TryCancelQueuedJob(job.JobId);
                return;
            }
            m_confirmId = job.JobId;
            RefreshWaiting();
        }

        private void Update()
        {
            if (m_data != null)
                UpdateClocks();
        }

        private void UpdateClocks()
        {
            long now = m_data.UtcMilliseconds;
            for (int i = 0; i < m_timers.Count; i++)
            {
                var (job, row, previous) = m_timers[i];
                long seconds = WorkDisplay.Seconds(job, now);
                if (seconds == previous)
                    continue;
                row.SetValue($"{WorkDisplay.Clock(seconds)}   ›");
                m_timers[i] = (job, row, seconds);
            }
        }
    }
}
