using System.Collections.Generic;
using Data;
using Data.Enum;
using Data.Model;
using GameEnvironment.Controller;
using Sound;
using UnityEngine;

namespace GameEnvironment.View
{
    internal sealed class PlotWorkView : MonoBehaviour
    {
        private ConstructionJobState m_state;
        private IApplicationData m_data;
        private ParticleSystem m_dust;
        private SpriteRenderer m_paint;
        private readonly List<MeshRenderer> m_debris = new();
        private int m_removed;
        private long m_lastUpdateMs;

        internal ConstructionJob Job { get; private set; }
        internal bool IsCurrent => Job.State == m_state;

        internal void Init(ConstructionJob job, IApplicationData data, PlaceHolder plot, ParticleSystem dust)
        {
            Job = job;
            m_state = job.State;
            m_data = data;
            m_dust = dust;
            if (m_state == ConstructionJobState.Queued && job.Kind == ConstructionJobKind.Build && plot.PlotPaint)
            {
                m_paint = plot.PlotPaint;
                m_paint.enabled = false;
            }
            if (m_state == ConstructionJobState.Queued || plot.Rubble == null)
            {
                enabled = false;
                return;
            }

            // The districts group wreckage differently. Preserve paving, paint and disabled meshes.
            foreach (var group in plot.Rubble)
            foreach (var mesh in group.GetComponentsInChildren<MeshRenderer>())
                if (mesh.enabled && mesh.bounds.max.y > plot.transform.position.y + .1f)
                    m_debris.Add(mesh);

            m_debris.Sort((a, b) => a.bounds.size.sqrMagnitude.CompareTo(b.bounds.size.sqrMagnitude));
            UpdateClearance(restore: true);
        }

        private void LateUpdate()
        {
            if (IsCurrent && m_data.AppStatus == AppStatus.Running)
                UpdateClearance(restore: false);
        }

        private void UpdateClearance(bool restore)
        {
            long now = m_data.UtcMilliseconds;
            // Remove small debris in passes and reserve the largest pieces for the paid collapse.
            int pass = Mathf.FloorToInt((float)Job.Progress(now) * 5);
            int target = m_debris.Count * Mathf.Min(pass, 4) / 5;
            long beat = (now - Job.StartedAtUtcMs) / 2200;
            bool pulse = beat > (m_lastUpdateMs - Job.StartedAtUtcMs) / 2200;
            if (!restore && now - m_lastUpdateMs < 500 && m_dust && m_debris.Count > 0 &&
                (target > m_removed || pulse))
            {
                var piece = m_debris[m_removed].bounds;
                m_dust.transform.position = new Vector3(piece.center.x, transform.position.y + .5f, piece.center.z);
                m_dust.Play();
                if (pulse && beat % 4 == 2)
                    SoundSystem.Instance.PlayWorkPulse(SoundType.ClearRubble, Job.RemainingMs(now) / 1000f);
            }
            m_lastUpdateMs = now;

            while (m_removed < target)
                m_debris[m_removed++].enabled = false;
            while (m_removed > target)
                m_debris[--m_removed].enabled = true;
        }

        internal void Remove()
        {
            if (m_paint)
                m_paint.enabled = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDisable()
        {
            while (m_removed > 0)
            {
                var piece = m_debris[--m_removed];
                if (piece)
                    piece.enabled = true;
            }
        }
    }
}
