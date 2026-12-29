using System;
using Common.Pattern.BobbleEvent;
using Data.Enum;
using Data.Events;
using Data.Interface;
using Data.Model;
using DG.Tweening;
using Sound;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GameEnvironment.View
{
    internal class BuildingView : MonoBehaviour, IBuildingView, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        private const int DefaultDragThreshold = 10;
        private readonly PointerTap m_tap = new();
        private string m_id;
        private Sequence m_construction;
        private ParticleSystem m_completion;
        private BuildingModel m_work;
        private SoundSystem m_workAudio;
        private Func<long> m_remainingMs;
        private bool m_upgrading;
        private float m_duration;

        public GameObject GameObject => gameObject;
        internal bool IsFinishing => m_work is { IsBusy: false } || m_completion && m_completion.IsAlive();
        public bool IsUnderConstruction => m_work?.IsBusy == true;
        public Node Node { get; } = new();

        public void Init(BuildingModel model)
        {
            m_tap.Cancel();
            m_id = model.Id;
        }

        internal void PlayConstruction(BuildingModel model, bool headquarters, Func<long> remainingMs)
        {
            ClearEffects();
            if (!isActiveAndEnabled || !model.IsBusy)
                return;

            m_work = model;
            m_upgrading = model.Construction == ConstructionStatus.Upgrading;
            m_remainingMs = remainingMs;
            m_duration = model.ConstructionSeconds > 0 ? model.ConstructionSeconds : model.Template.ConstructionSeconds;
            if (m_duration <= BuildingEffects.ShortWorkSeconds)
            {
                m_workAudio = SoundSystem.Instance;
                m_workAudio.SetWorkActive(m_upgrading, true, m_remainingMs);
            }

            var effects = Resources.Load<BuildingEffects>(nameof(BuildingEffects));
            if (effects)
            {
                m_construction = effects.Play(transform, m_upgrading, headquarters, m_duration, out m_completion);
                if (m_construction == null)
                    return;

                if (model.IsConstructing)
                    BuildingEffects.FadeBakedShadows(m_construction, transform, m_duration);
                m_construction.SetAutoKill(false);

                if (m_duration > BuildingEffects.ShortWorkSeconds)
                    SeekWork();
                else
                {
                    // The fast profile uses the original short, continuous animation.
                    m_construction.timeScale = m_construction.Duration() / m_duration;
                    m_construction.Goto(ElapsedSeconds() * m_construction.timeScale, andPlay: true);
                }
            }
        }

        private float ElapsedSeconds() => Mathf.Clamp(m_duration - m_remainingMs() / 1000f, 0, m_duration);

        private void SeekWork()
        {
            // Long jobs use the same clock as the scheduler, including after suspension.
            m_construction.Goto(ElapsedSeconds(), andPlay: false);
        }

        private void LateUpdate()
        {
            if (m_work != null && m_work.IsBusy && m_construction != null &&
                m_duration > BuildingEffects.ShortWorkSeconds)
                SeekWork();
            else if (m_work != null && !m_work.IsBusy)
            {
                StopWorkAudio();
                // Completing the tween also happens on cancellation. Celebrate only a confirmed finish.
                if (m_completion)
                {
                    m_completion.transform.SetParent(transform, true);
                    m_completion.Play();
                }
                m_construction?.Kill(complete: true);
                m_work = null;
                m_construction = null;
            }
            else if (m_work == null && m_completion && !m_completion.IsAlive())
            {
                ClearEffects();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            var system = EventSystem.current;
            var threshold = system && system.pixelDragThreshold > 0 ? system.pixelDragThreshold : DefaultDragThreshold;
            m_tap.Begin(eventData.pointerId, eventData.position, threshold);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                m_tap.Sample(eventData.pointerId, eventData.position, false);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left &&
                m_tap.Sample(eventData.pointerId, eventData.position, true) && !eventData.dragging)
            {
                Node.TriggerEvent(new BuildingRequestEventArgs(m_id));
            }
        }

        private void OnDisable()
        {
            m_tap.Cancel();
            ClearEffects();
        }

        private void StopWorkAudio()
        {
            if (m_workAudio)
                m_workAudio.SetWorkActive(m_upgrading, false, m_remainingMs);
            m_remainingMs = null;
            m_workAudio = null;
        }

        private void ClearEffects()
        {
            StopWorkAudio();
            if (m_completion)
            {
                m_completion.gameObject.SetActive(false);
                Destroy(m_completion.gameObject);
                m_completion = null;
            }
            m_construction?.Kill(complete: true);
            m_construction = null;
            m_work = null;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                m_tap.Cancel();
            }
        }
    }
}
